namespace DataBrokerFingerprint.Engine;

public sealed class UsernameModule : IScanModule
{
    public string Id => "username";
    public string DisplayName => "Usernames";
    public string Description => "Looks up public profile URLs for each username you entered.";
    public FindingCategory Category => FindingCategory.Username;
    public bool IsEnabledByDefault => true;

    public bool CanRun(SubjectProfile subject, ScanOptions options, ScanConsent consent) =>
        options.ModuleEnabled(Id) && subject.HasUsername;

    public Task RunAsync(ScanContext context, CancellationToken cancellationToken)
    {
        var jobs = new List<UsernameJob>();
        foreach (var username in context.Session.Subject.NormalizedUsernames())
        {
            foreach (var site in context.Catalog.UsernameSites)
                jobs.Add(new UsernameJob(username, site));
        }

        return ParallelSources.RunAsync(
            jobs,
            context,
            this,
            static job => job.Site.Name,
            (job, ct) => CheckAsync(context, job, ct),
            cancellationToken);
    }

    private static async Task CheckAsync(ScanContext context, UsernameJob job, CancellationToken cancellationToken)
    {
        var extra = QueryContext.From(context.Session.Subject, username: job.Username);
        var uri = UrlExpander.TryExpand(job.Site.ProfileUrlTemplate, context.Session.Subject, extra);
        if (uri is null)
            return;

        context.NoteChecked();
        var site = job.Site;
        ScanHttpResponse response;
        try
        {
            response = site.HeadOnly
                ? await context.Http.HeadAsync(uri, cancellationToken).ConfigureAwait(false)
                : await context.Http.GetAsync(uri, cancellationToken).ConfigureAwait(false);

            if (site.HeadOnly && response.StatusCode is 405 or 501)
                response = await context.Http.GetAsync(uri, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }

        if (response.Blocked)
            context.NoteBlocked();

        if (IsNotFound(site, response))
            return;

        if (response.TimedOut || response.Blocked)
        {
            context.Add(new Finding
            {
                Id = FindingFactory.NewId(),
                SourceId = site.Id,
                SourceName = site.Name,
                Category = site.Category,
                Confidence = FindingConfidence.Possible,
                Title = $"Possible {site.Name} profile",
                Summary = "The profile URL could not be confirmed automatically. Open it in your browser to verify.",
                ListingUri = uri,
                OptOutUri = FindingFactory.TryLink(site.OptOutUrl),
                HomepageUri = FindingFactory.TryHttp(site.Homepage),
                MatchedAttributes = ["username"],
                Removal = BrokerPlaybook.FromSite(site),
                WasFetched = false,
                BlockReason = response.BlockReason ?? (response.TimedOut ? "Timed out" : "Blocked")
            });
            return;
        }

        var existsBodyHit = site.ExistsBody.Count > 0
            && site.ExistsBody.Any(s => response.Body.Contains(s, StringComparison.OrdinalIgnoreCase));
        var confirmed = existsBodyHit || response.StatusCode is >= 200 and < 300;

        context.Add(new Finding
        {
            Id = FindingFactory.NewId(),
            SourceId = site.Id,
            SourceName = site.Name,
            Category = site.Category,
            Confidence = confirmed ? FindingConfidence.Confirmed : FindingConfidence.Likely,
            Title = $"{site.Name} profile exists",
            Summary = "A public profile responded at the constructed username URL.",
            ListingUri = response.FinalUri ?? uri,
            OptOutUri = FindingFactory.TryLink(site.OptOutUrl),
            HomepageUri = FindingFactory.TryHttp(site.Homepage),
            MatchedAttributes = ["username"],
            Removal = BrokerPlaybook.FromSite(site),
            WasFetched = true
        });
    }

    private static bool IsNotFound(UsernameSiteDefinition site, ScanHttpResponse response)
    {
        if (site.NotFoundStatus.Contains(response.StatusCode))
            return true;
        if (response.TimedOut || response.Blocked)
            return false;
        return site.NotFoundBody.Any(s =>
            s.Length > 0 && response.Body.Contains(s, StringComparison.OrdinalIgnoreCase));
    }

    private readonly record struct UsernameJob(string Username, UsernameSiteDefinition Site);
}
