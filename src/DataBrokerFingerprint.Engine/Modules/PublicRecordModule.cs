namespace DataBrokerFingerprint.Engine;

public sealed class PublicRecordModule : IScanModule
{
    public string Id => "public-record";
    public string DisplayName => "Public records";
    public string Description => "Points at property and court indexes. Official recorders often cannot fully erase public records.";
    public FindingCategory Category => FindingCategory.PublicRecord;
    public bool IsEnabledByDefault => true;

    public bool CanRun(SubjectProfile subject, ScanOptions options, ScanConsent consent) =>
        options.ModuleEnabled(Id) && subject.HasName;

    public Task RunAsync(ScanContext context, CancellationToken cancellationToken)
    {
        var subject = context.Session.Subject;
        var brokers = context.Catalog
            .ForCountry(subject.Country, FindingCategory.PublicRecord)
            .Where(b => AttributeMatcher.HasRequired(subject, b))
            .Where(static b => !string.IsNullOrWhiteSpace(b.SearchUrlTemplate))
            .ToArray();

        return ParallelSources.RunAsync(
            brokers,
            context,
            this,
            static b => b.Name,
            (broker, ct) => BrokerProbe.ProbeTemplateAsync(context, broker, broker.SearchUrlTemplate, extra: null, ct),
            cancellationToken);
    }
}
