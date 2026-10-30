namespace DataBrokerFingerprint.Engine;

public sealed class PeopleSearchModule : IScanModule
{
    public string Id => "people-search";
    public string DisplayName => "People search";
    public string Description => "Checks public people-search listing pages and constructs browser URLs when a site is JavaScript-only.";
    public FindingCategory Category => FindingCategory.PeopleSearch;
    public bool IsEnabledByDefault => true;

    public bool CanRun(SubjectProfile subject, ScanOptions options, ScanConsent consent) =>
        options.ModuleEnabled(Id) && subject.HasName;

    public Task RunAsync(ScanContext context, CancellationToken cancellationToken)
    {
        var subject = context.Session.Subject;
        var brokers = context.Catalog
            .ForCountry(subject.Country, FindingCategory.PeopleSearch)
            .Where(static b => !string.IsNullOrWhiteSpace(b.SearchUrlTemplate))
            .Where(b => AttributeMatcher.HasRequired(subject, b))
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
