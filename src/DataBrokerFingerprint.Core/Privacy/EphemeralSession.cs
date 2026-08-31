using DataBrokerFingerprint.Core.Models;

namespace DataBrokerFingerprint.Core.Privacy;

/// <summary>
/// The only place subject data and findings are allowed to live. Dispose/Wipe clears collections
/// and does not write anything.
/// </summary>
public sealed class EphemeralSession : IDisposable
{
    private readonly object _gate = new();
    private bool _wiped;

    public SubjectProfile Subject { get; } = new();
    public ScanConsent Consent { get; } = new();
    public ScanOptions Options { get; } = new();
    public ScanResult Result { get; } = new();
    public List<RemovalChecklistItem> RemovalChecklist { get; } = [];

    public bool IsWiped
    {
        get { lock (_gate) return _wiped; }
    }

    public bool HasSubjectData =>
        !IsWiped && (Subject.HasMinimumIdentity || Result.Findings.Count > 0);

    public void ResetForNewSearch()
    {
        lock (_gate)
        {
            ThrowIfWiped();
            Subject.Clear();
            Consent.Clear();
            Result.Clear();
            Result.Phase = ScanPhase.Idle;
            RemovalChecklist.Clear();
        }
    }

    public void ReplaceFindings(IEnumerable<Finding> findings, int sourcesChecked, int sourcesBlocked)
    {
        lock (_gate)
        {
            ThrowIfWiped();
            Result.Findings.Clear();
            Result.Findings.AddRange(findings);
            Result.Summary = FingerprintSummary.From(Result.Findings, sourcesChecked, sourcesBlocked);
            Result.Phase = ScanPhase.Completed;
            RebuildChecklist();
        }
    }

    public void Wipe()
    {
        lock (_gate)
        {
            Subject.Clear();
            Consent.Clear();
            Result.Clear();
            RemovalChecklist.Clear();
            _wiped = true;
        }

        MemoryWipe.Collect();
    }

    public void Dispose() => Wipe();

    public void ThrowIfWiped()
    {
        if (_wiped)
            throw new InvalidOperationException("Session has been wiped.");
    }

    private void RebuildChecklist()
    {
        RemovalChecklist.Clear();
        foreach (var finding in Result.Findings.Where(static f => f.OptOutUri is not null || f.Removal is not null))
        {
            RemovalChecklist.Add(new RemovalChecklistItem
            {
                FindingId = finding.Id,
                SourceName = finding.SourceName,
                OptOutUri = finding.OptOutUri ?? TryUri(finding.Removal?.OptOutUrl)
            });
        }
    }

    private static Uri? TryUri(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) ? uri : null;
}
