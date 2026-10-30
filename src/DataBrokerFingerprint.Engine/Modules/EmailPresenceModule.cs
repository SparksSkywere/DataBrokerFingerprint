namespace DataBrokerFingerprint.Engine;

public sealed class EmailPresenceModule : IScanModule
{
    public string Id => "email";
    public string DisplayName => "Email presence";
    public string Description => "Checks the public Gravatar hash and email-capable people-search templates.";
    public FindingCategory Category => FindingCategory.Email;
    public bool IsEnabledByDefault => true;

    public bool CanRun(SubjectProfile subject, ScanOptions options, ScanConsent consent) =>
        options.ModuleEnabled(Id) && subject.HasEmail;

    public Task RunAsync(ScanContext context, CancellationToken cancellationToken)
    {
        var emails = context.Session.Subject.NormalizedEmails().ToArray();
        var brokers = context.Catalog.Brokers
            .Where(static b => !string.IsNullOrWhiteSpace(b.EmailSearchUrlTemplate))
            .Where(static b => b.Id is not "hibp")
            .Where(b => b.AppliesTo(context.Session.Subject.Country))
            .ToArray();

        var jobs = new List<EmailJob>();
        foreach (var email in emails)
        {
            jobs.Add(new EmailJob(email, Gravatar: true, Broker: null));
            foreach (var broker in brokers)
                jobs.Add(new EmailJob(email, Gravatar: false, Broker: broker));
        }

        return ParallelSources.RunAsync(
            jobs,
            context,
            this,
            job => job.Gravatar ? "Gravatar" : job.Broker!.Name,
            (job, ct) => job.Gravatar
                ? CheckGravatarAsync(context, job.Email, ct)
                : CheckBrokerAsync(context, job.Email, job.Broker!, ct),
            cancellationToken);
    }

    private static async Task CheckGravatarAsync(ScanContext context, string email, CancellationToken cancellationToken)
    {
        context.NoteChecked();
        var gravatar = context.Catalog.Brokers.FirstOrDefault(static b => b.Id == "gravatar");
        var hashes = new[] { GravatarLookup.Md5Hex(email), GravatarLookup.Sha256Hex(email) };

        foreach (var hash in hashes)
        {
            ScanHttpResponse response;
            try
            {
                response = await context.Http.GetAsync(GravatarLookup.AvatarUri(hash), cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }

            if (response.Blocked)
            {
                context.NoteBlocked();
                var listing = GravatarLookup.ProfileUri(hash);
                if (gravatar is not null)
                {
                    context.Add(FindingFactory.PossibleListing(gravatar, context.Session.Subject, listing, response.BlockReason));
                }
                else
                {
                    context.Add(new Finding
                    {
                        Id = FindingFactory.NewId(),
                        SourceId = "gravatar",
                        SourceName = "Gravatar",
                        Category = FindingCategory.Email,
                        Confidence = FindingConfidence.Possible,
                        Title = "Possible Gravatar profile",
                        Summary = "The avatar endpoint blocked the check. Open the profile in your browser to verify.",
                        ListingUri = listing,
                        OptOutUri = FindingFactory.TryHttp("https://gravatar.com/profile/avatars"),
                        HomepageUri = FindingFactory.TryHttp("https://gravatar.com"),
                        MatchedAttributes = ["email"],
                        WasFetched = false,
                        BlockReason = response.BlockReason
                    });
                }

                return;
            }

            if (response.StatusCode == 404)
                continue;

            if (response.StatusCode is >= 200 and < 300)
            {
                var profile = GravatarLookup.ProfileUri(hash);
                if (gravatar is not null)
                {
                    context.Add(FindingFactory.FromBroker(
                        gravatar,
                        context.Session.Subject,
                        FindingConfidence.Confirmed,
                        "Gravatar profile exists",
                        "A public Gravatar avatar is published for this email hash. Review and change or remove it in the Gravatar account.",
                        profile,
                        wasFetched: true,
                        matched: ["email"]));
                }
                else
                {
                    context.Add(new Finding
                    {
                        Id = FindingFactory.NewId(),
                        SourceId = "gravatar",
                        SourceName = "Gravatar",
                        Category = FindingCategory.Email,
                        Confidence = FindingConfidence.Confirmed,
                        Title = "Gravatar profile exists",
                        Summary = "A public Gravatar avatar is published for this email hash.",
                        ListingUri = profile,
                        OptOutUri = FindingFactory.TryHttp("https://gravatar.com/profile/avatars"),
                        HomepageUri = FindingFactory.TryHttp("https://gravatar.com"),
                        MatchedAttributes = ["email"],
                        WasFetched = true
                    });
                }

                return;
            }
        }
    }

    private static Task CheckBrokerAsync(
        ScanContext context,
        string email,
        BrokerDefinition broker,
        CancellationToken cancellationToken)
    {
        var extra = QueryContext.From(context.Session.Subject, email: email);
        return BrokerProbe.ProbeTemplateAsync(context, broker, broker.EmailSearchUrlTemplate, extra, cancellationToken);
    }

    private readonly record struct EmailJob(string Email, bool Gravatar, BrokerDefinition? Broker);
}
