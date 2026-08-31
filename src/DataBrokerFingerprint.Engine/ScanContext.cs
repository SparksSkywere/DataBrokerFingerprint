namespace DataBrokerFingerprint.Engine;

public sealed class ScanContext
{
    private int _sourcesChecked;
    private int _sourcesBlocked;

    public required EphemeralSession Session { get; init; }
    public required BrokerCatalog Catalog { get; init; }
    public required PrivacyHttpClient Http { get; init; }
    public required IProgress<ScanProgress>? Progress { get; init; }
    public required ConcurrentBag<Finding> Findings { get; init; }

    public int SourcesChecked
    {
        get => Volatile.Read(ref _sourcesChecked);
        set => Volatile.Write(ref _sourcesChecked, value);
    }

    public int SourcesBlocked
    {
        get => Volatile.Read(ref _sourcesBlocked);
        set => Volatile.Write(ref _sourcesBlocked, value);
    }

    public void NoteChecked() => Interlocked.Increment(ref _sourcesChecked);

    public void NoteBlocked() => Interlocked.Increment(ref _sourcesBlocked);

    public void Report(string moduleId, string moduleName, string sourceDisplayName, string message, int done, int total)
    {
        var safeSource = PrivacySanitizer.Strip(sourceDisplayName);
        var safeMessage = PrivacySanitizer.Strip(message);
        var subject = Session.Subject;
        if (PrivacySanitizer.ContainsSubject(safeSource, subject))
            safeSource = moduleName;
        if (PrivacySanitizer.ContainsSubject(safeMessage, subject))
            safeMessage = "Checking source";

        try
        {
            Progress?.Report(new ScanProgress(
                moduleId,
                moduleName,
                safeSource,
                safeMessage,
                done,
                total));
        }
        catch
        {
            // Progress sinks must never fail the scan.
        }
    }

    public void Add(Finding finding) => Findings.Add(finding);
}
