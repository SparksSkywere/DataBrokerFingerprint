namespace DataBrokerFingerprint.Engine;

public interface IScanModule
{
    string Id { get; }
    string DisplayName { get; }
    string Description { get; }
    FindingCategory Category { get; }
    bool IsEnabledByDefault { get; }
    bool CanRun(SubjectProfile subject, ScanOptions options, ScanConsent consent);
    Task RunAsync(ScanContext context, CancellationToken cancellationToken);
}
