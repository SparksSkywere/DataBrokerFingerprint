namespace DataBrokerFingerprint.Engine;

public sealed class WebSearchModule : IScanModule
{
    private const int MaxHosts = 12;

    public string Id => "web";
    public string DisplayName => "Web mentions";
    public string Description => "Searches the DuckDuckGo HTML index for public mentions of the identifiers you entered.";
    public FindingCategory Category => FindingCategory.WebMention;
    public bool IsEnabledByDefault => true;

    public bool CanRun(SubjectProfile subject, ScanOptions options, ScanConsent consent) =>
        options.ModuleEnabled(Id) && (subject.HasName || subject.HasEmail || subject.HasPhone);

    public async Task RunAsync(ScanContext context, CancellationToken cancellationToken)
    {
        var queries = BuildQueries(context.Session.Subject, context.Catalog);
        if (queries.Count == 0)
            return;

        var seenHosts = new ConcurrentDictionary<string, byte>(StringComparer.OrdinalIgnoreCase);
        var done = 0;
        var total = queries.Count;

        var tasks = queries.Select((query, index) => RunQueryAsync(
            context,
            query,
            index,
            total,
            seenHosts,
            () => Interlocked.Increment(ref done),
            cancellationToken));

        await Task.WhenAll(tasks).ConfigureAwait(false);
    }

    private async Task RunQueryAsync(
        ScanContext context,
        string query,
        int index,
        int total,
        ConcurrentDictionary<string, byte> seenHosts,
        Func<int> markDone,
        CancellationToken cancellationToken)
    {
        var label = $"web index {index + 1}/{total}";
        try
        {
            context.Report(Id, DisplayName, label, "Checking web index", index, total);
            context.NoteChecked();

            var uri = new Uri("https://html.duckduckgo.com/html/?q=" + Uri.EscapeDataString(query));
            ScanHttpResponse response;
            try
            {
                response = await context.Http.GetAsync(uri, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (response.Blocked)
            {
                context.NoteBlocked();
                return;
            }

            if (response.TimedOut || response.StatusCode is < 200 or >= 300)
                return;

            var subject = context.Session.Subject;
            foreach (var hit in DuckDuckGoParser.Parse(response.Body))
            {
                if (seenHosts.Count >= MaxHosts)
                    return;

                var hostKey = NormalizeHost(hit.Host);
                if (!seenHosts.TryAdd(hostKey, 0))
                    continue;

                var blob = hit.Title + " " + hit.Snippet;
                var matched = AttributeMatcher.MatchedInText(subject, blob);
                var likely = matched.Contains("name")
                             && (matched.Contains("city") || matched.Contains("state") || matched.Contains("email") || matched.Contains("phone"));
                var confidence = likely ? FindingConfidence.Likely : FindingConfidence.Possible;
                var evidence = string.IsNullOrEmpty(hit.Snippet)
                    ? Array.Empty<string>()
                    : new[] { Truncate(hit.Snippet, 180) };

                var optOut = FindingFactory.TryLink(context.Catalog.OptOutUrlForHost(hostKey));
                context.Add(new Finding
                {
                    Id = FindingFactory.NewId(),
                    SourceId = "web:" + hostKey,
                    SourceName = hostKey,
                    Category = FindingCategory.WebMention,
                    Confidence = confidence,
                    Title = $"Web mention on {hostKey}",
                    Summary = optOut is null
                        ? "A public web index listed this host. Open the page and request removal from that site if the listing is yours."
                        : "A public web index listed this host. Use this site's own opt-out page — not another brand's form.",
                    ListingUri = hit.Url,
                    OptOutUri = optOut,
                    HomepageUri = TryOrigin(hit.Url),
                    MatchedAttributes = matched,
                    Evidence = evidence,
                    WasFetched = true
                });
            }
        }
        catch (OperationCanceledException)
        {
            // Partial results.
        }
        catch (Exception ex)
        {
            context.Report(Id, DisplayName, label, PrivacySanitizer.ExceptionMessage(ex), index, total);
        }
        finally
        {
            var n = markDone();
            context.Report(Id, DisplayName, label, "Source finished", n, total);
        }
    }

    private static List<string> BuildQueries(SubjectProfile subject, BrokerCatalog catalog)
    {
        var queries = new List<string>();
        if (subject.HasName)
        {
            var first = NameNormalizer.TitleCase(subject.FirstName.Trim());
            var last = NameNormalizer.TitleCase(subject.LastName.Trim());
            var loc = string.Join(' ', new[]
                {
                    subject.City.Trim(),
                    Geography.NormalizeRegion(subject.Country, subject.State),
                    Geography.CountryName(subject.Country)
                }
                .Where(static s => s.Length > 0));
            queries.Add($"\"{first} {last}\" {loc}".Trim());
        }

        if (subject.HasEmail)
        {
            var email = subject.NormalizedEmails().FirstOrDefault();
            if (!string.IsNullOrEmpty(email))
                queries.Add($"\"{email}\"");
        }

        if (subject.HasPhone)
        {
            var phone = subject.Phones.FirstOrDefault(p => PhoneNormalizer.Digits(p, subject.Country).Length >= 8);
            if (!string.IsNullOrEmpty(phone))
                queries.Add(PhoneNormalizer.Dashed(phone, subject.Country));
        }

        if (subject.HasName)
        {
            var quoted =
                $"\"{NameNormalizer.TitleCase(subject.FirstName.Trim())} {NameNormalizer.TitleCase(subject.LastName.Trim())}\"";
            foreach (var broker in catalog.ForCountry(subject.Country, FindingCategory.PeopleSearch).Take(3))
            {
                var host = BrokerCatalog.NormalizeHost(TryHost(broker.Homepage));
                if (host.Length > 0)
                    queries.Add($"site:{host} {quoted}");
            }
        }

        return queries;
    }

    private static string? TryHost(string? homepage) =>
        Uri.TryCreate(homepage, UriKind.Absolute, out var uri) ? uri.Host : null;

    private static string NormalizeHost(string host)
    {
        var h = host.Trim().TrimEnd('.');
        if (h.StartsWith("www.", StringComparison.OrdinalIgnoreCase) && h.Length > 4)
            h = h[4..];
        return h.ToLowerInvariant();
    }

    private static Uri? TryOrigin(Uri uri)
    {
        try
        {
            return new Uri(uri.GetLeftPart(UriPartial.Authority));
        }
        catch
        {
            return null;
        }
    }

    private static string Truncate(string value, int max)
    {
        var collapsed = HtmlText.CollapseWhitespace(value);
        return collapsed.Length <= max ? collapsed : collapsed[..max];
    }
}
