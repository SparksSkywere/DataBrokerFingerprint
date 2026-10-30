namespace DataBrokerFingerprint.Engine;

public sealed class PhoneModule : IScanModule
{
    public string Id => "phone";
    public string DisplayName => "Phone listings";
    public string Description => "Checks reverse-phone templates on public people-search sites.";
    public FindingCategory Category => FindingCategory.Phone;
    public bool IsEnabledByDefault => true;

    public bool CanRun(SubjectProfile subject, ScanOptions options, ScanConsent consent) =>
        options.ModuleEnabled(Id) && subject.HasPhone;

    public Task RunAsync(ScanContext context, CancellationToken cancellationToken)
    {
        var country = context.Session.Subject.Country;
        var phones = context.Session.Subject.Phones
            .Where(p => PhoneNormalizer.Digits(p, country).Length >= 8)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var brokers = context.Catalog.Brokers
            .Where(static b => !string.IsNullOrWhiteSpace(b.PhoneSearchUrlTemplate))
            .Where(b => b.AppliesTo(country))
            .ToArray();

        var jobs = new List<PhoneJob>();
        foreach (var phone in phones)
        {
            foreach (var broker in brokers)
                jobs.Add(new PhoneJob(phone, broker));
        }

        return ParallelSources.RunAsync(
            jobs,
            context,
            this,
            static job => job.Broker.Name,
            (job, ct) =>
            {
                var extra = QueryContext.From(context.Session.Subject, phone: job.Phone);
                return BrokerProbe.ProbeTemplateAsync(
                    context,
                    job.Broker,
                    job.Broker.PhoneSearchUrlTemplate,
                    extra,
                    ct);
            },
            cancellationToken);
    }

    private readonly record struct PhoneJob(string Phone, BrokerDefinition Broker);
}
