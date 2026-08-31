namespace DataBrokerFingerprint.Engine;

public sealed class BreachModule : IScanModule
{
    public string Id => "breach";
    public string DisplayName => "Breach check";
    public string Description => "Opens Have I Been Pwned for each email. Off by default; the service will see the address if you visit the page.";
    public FindingCategory Category => FindingCategory.Breach;
    public bool IsEnabledByDefault => false;

    public bool CanRun(SubjectProfile subject, ScanOptions options, ScanConsent consent) =>
        options.ModuleEnabled(Id)
        && options.SearchBreaches
        && consent.AllowsBreachLookup
        && subject.HasEmail;

    public Task RunAsync(ScanContext context, CancellationToken cancellationToken)
    {
        var emails = context.Session.Subject.NormalizedEmails().ToArray();
        return ParallelSources.RunAsync(
            emails,
            context,
            this,
            static _ => "Have I Been Pwned",
            (email, ct) => CheckAsync(context, email, ct),
            cancellationToken);
    }

    private static async Task CheckAsync(ScanContext context, string email, CancellationToken cancellationToken)
    {
        context.NoteChecked();
        var listing = new Uri("https://haveibeenpwned.com/account/" + Uri.EscapeDataString(email));
        var hibp = context.Catalog.Brokers.FirstOrDefault(static b => b.Id == "hibp");
        var optOut = FindingFactory.TryHttp(hibp?.OptOutUrl) ?? FindingFactory.TryHttp("https://haveibeenpwned.com/OptOut");
        var homepage = FindingFactory.TryHttp(hibp?.Homepage) ?? FindingFactory.TryHttp("https://haveibeenpwned.com");

        var wasFetched = false;
        string? blockReason = null;
        try
        {
            var response = await context.Http.GetAsync(listing, cancellationToken).ConfigureAwait(false);
            wasFetched = !response.TimedOut;
            if (response.Blocked)
            {
                context.NoteBlocked();
                blockReason = response.BlockReason;
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            wasFetched = false;
        }

        var finding = hibp is not null
            ? FindingFactory.FromBroker(
                hibp,
                context.Session.Subject,
                FindingConfidence.Informational,
                "Check Have I Been Pwned",
                "Open this page in your browser. Have I Been Pwned will see the email address. This app does not call the paid API and does not store the result.",
                listing,
                wasFetched: wasFetched,
                blockReason: blockReason,
                matched: ["email"])
            : new Finding
            {
                Id = FindingFactory.NewId(),
                SourceId = "hibp",
                SourceName = "Have I Been Pwned",
                Category = FindingCategory.Breach,
                Confidence = FindingConfidence.Informational,
                Title = "Check Have I Been Pwned",
                Summary = "Open this page in your browser. Have I Been Pwned will see the email address. This app does not call the paid API and does not store the result.",
                ListingUri = listing,
                OptOutUri = optOut,
                HomepageUri = homepage,
                MatchedAttributes = ["email"],
                WasFetched = wasFetched,
                BlockReason = blockReason
            };

        context.Add(finding);
    }
}
