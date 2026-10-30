namespace DataBrokerFingerprint.Engine;

public sealed class DataBrokerModule : IScanModule
{
    public string Id => "data-broker";
    public string DisplayName => "Data brokers";
    public string Description => "Maps opt-out portals for brokers that hold marketing or identity files, and probes public search pages when they exist.";
    public FindingCategory Category => FindingCategory.DataBroker;
    public bool IsEnabledByDefault => true;

    public bool CanRun(SubjectProfile subject, ScanOptions options, ScanConsent consent) =>
        options.ModuleEnabled(Id) && subject.HasMinimumIdentity;

    public Task RunAsync(ScanContext context, CancellationToken cancellationToken)
    {
        var brokers = context.Catalog.ForCountry(context.Session.Subject.Country, FindingCategory.DataBroker).ToArray();
        return ParallelSources.RunAsync(
            brokers,
            context,
            this,
            static b => b.Name,
            async (broker, ct) =>
            {
                context.Add(FindingFactory.OptOutAvailable(broker, context.Session.Subject));

                if (string.IsNullOrWhiteSpace(broker.SearchUrlTemplate)
                    || !AttributeMatcher.HasRequired(context.Session.Subject, broker))
                {
                    context.NoteChecked();
                    return;
                }

                await BrokerProbe.ProbeTemplateAsync(
                        context,
                        broker,
                        broker.SearchUrlTemplate,
                        extra: null,
                        ct)
                    .ConfigureAwait(false);
            },
            cancellationToken);
    }
}
