namespace DataBrokerFingerprint.Engine;

public sealed class SocialSurfaceModule : IScanModule
{
    public string Id => "social";
    public string DisplayName => "Social surfaces";
    public string Description => "Constructs public directory and profile URLs for social networks so you can review them in a browser.";
    public FindingCategory Category => FindingCategory.Social;
    public bool IsEnabledByDefault => true;

    public bool CanRun(SubjectProfile subject, ScanOptions options, ScanConsent consent) =>
        options.ModuleEnabled(Id) && (subject.HasName || subject.HasUsername);

    public Task RunAsync(ScanContext context, CancellationToken cancellationToken)
    {
        var jobs = new List<SocialJob>();
        var subject = context.Session.Subject;

        if (subject.HasName)
        {
            foreach (var broker in context.Catalog.ForCountry(subject.Country, FindingCategory.Social))
            {
                if (string.IsNullOrWhiteSpace(broker.SearchUrlTemplate))
                    continue;
                if (!AttributeMatcher.HasRequired(subject, broker))
                    continue;
                jobs.Add(SocialJob.ForBroker(broker));
            }
        }

        if (subject.HasUsername)
        {
            foreach (var site in context.Catalog.UsernameSites.Where(static s => s.Category == FindingCategory.Social))
            {
                foreach (var username in subject.NormalizedUsernames())
                    jobs.Add(SocialJob.ForUsername(site, username));
            }
        }

        return ParallelSources.RunAsync(
            jobs,
            context,
            this,
            static job => job.DisplayName,
            (job, ct) => job.Broker is not null
                ? ProbeBrokerAsync(context, job.Broker, ct)
                : ProbeUsernameAsync(context, job.Site!, job.Username!, ct),
            cancellationToken);
    }

    private static Task ProbeBrokerAsync(ScanContext context, BrokerDefinition broker, CancellationToken cancellationToken) =>
        BrokerProbe.ProbeTemplateAsync(context, broker, broker.SearchUrlTemplate, extra: null, cancellationToken);

    private static async Task ProbeUsernameAsync(
        ScanContext context,
        UsernameSiteDefinition site,
        string username,
        CancellationToken cancellationToken)
    {
        var extra = QueryContext.From(context.Session.Subject, username: username);
        var uri = UrlExpander.TryExpand(site.ProfileUrlTemplate, context.Session.Subject, extra);
        if (uri is null)
            return;

        context.NoteChecked();

        if (site.Id is "facebook" or "instagram" or "tiktok" or "x" or "linkedin" or "threads" or "youtube")
        {
            context.Add(UsernamePossible(site, uri));
            return;
        }

        ScanHttpResponse response;
        try
        {
            response = await context.Http.GetAsync(uri, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }

        if (response.Blocked)
            context.NoteBlocked();

        if (response.StatusCode is 404 ||
            site.NotFoundStatus.Contains(response.StatusCode) ||
            site.NotFoundBody.Any(s => s.Length > 0 && response.Body.Contains(s, StringComparison.OrdinalIgnoreCase)))
            return;

        if (response.Blocked || response.TimedOut)
        {
            context.Add(UsernamePossible(site, uri, response.BlockReason ?? (response.TimedOut ? "Timed out" : "Blocked")));
            return;
        }

        context.Add(new Finding
        {
            Id = FindingFactory.NewId(),
            SourceId = site.Id,
            SourceName = site.Name,
            Category = FindingCategory.Social,
            Confidence = FindingConfidence.Possible,
            Title = $"Possible {site.Name} profile",
            Summary = "Open this social profile in your browser to verify whether it is yours.",
            ListingUri = response.FinalUri ?? uri,
            OptOutUri = FindingFactory.TryLink(site.OptOutUrl),
            HomepageUri = FindingFactory.TryHttp(site.Homepage),
            MatchedAttributes = ["username"],
            Removal = BrokerPlaybook.FromSite(site),
            WasFetched = true
        });
    }

    private static Finding UsernamePossible(UsernameSiteDefinition site, Uri uri, string? blockReason = null) =>
        new()
        {
            Id = FindingFactory.NewId(),
            SourceId = site.Id,
            SourceName = site.Name,
            Category = FindingCategory.Social,
            Confidence = FindingConfidence.Possible,
            Title = $"Possible {site.Name} profile",
            Summary = "This network is best checked in your browser. Open the constructed profile URL to verify.",
            ListingUri = uri,
            OptOutUri = FindingFactory.TryLink(site.OptOutUrl),
            HomepageUri = FindingFactory.TryHttp(site.Homepage),
            MatchedAttributes = ["username"],
            Removal = BrokerPlaybook.FromSite(site),
            WasFetched = false,
            BlockReason = blockReason
        };

    private readonly record struct SocialJob(
        string DisplayName,
        BrokerDefinition? Broker,
        UsernameSiteDefinition? Site,
        string? Username)
    {
        public static SocialJob ForBroker(BrokerDefinition broker) =>
            new(broker.Name, broker, null, null);

        public static SocialJob ForUsername(UsernameSiteDefinition site, string username) =>
            new(site.Name, null, site, username);
    }
}
