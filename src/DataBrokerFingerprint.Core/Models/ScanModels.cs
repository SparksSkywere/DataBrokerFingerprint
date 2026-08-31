namespace DataBrokerFingerprint.Core.Models;

/// <summary>Progress payload. Must never contain the subject's name, email, phone, or raw URLs with query strings.</summary>
public sealed record ScanProgress(
    string ModuleId,
    string ModuleDisplayName,
    string SourceDisplayName,
    string Message,
    int CompletedUnits,
    int TotalUnits,
    bool IsError = false)
{
    public double Percent => TotalUnits <= 0 ? 0 : Math.Clamp(100.0 * CompletedUnits / TotalUnits, 0, 100);
}

public sealed class ScanResult
{
    public List<Finding> Findings { get; } = [];
    public FingerprintSummary Summary { get; set; } = new();
    public ScanPhase Phase { get; set; } = ScanPhase.Idle;
    public string? Error { get; set; }
    public TimeSpan Duration { get; set; }

    public void Clear()
    {
        Findings.Clear();
        Summary = new FingerprintSummary();
        Phase = ScanPhase.Wiped;
        Error = null;
        Duration = TimeSpan.Zero;
    }
}

public sealed class FingerprintSummary
{
    public int TotalFindings { get; set; }
    public int Confirmed { get; set; }
    public int Likely { get; set; }
    public int Possible { get; set; }
    public int Informational { get; set; }
    public int SourcesHit { get; set; }
    public int SourcesChecked { get; set; }
    public int SourcesBlocked { get; set; }
    public int RemovalActions { get; set; }
    public Dictionary<FindingCategory, int> ByCategory { get; } = [];
    public DateTimeOffset? CompletedAt { get; set; }

    public static FingerprintSummary From(IReadOnlyList<Finding> findings, int sourcesChecked, int sourcesBlocked)
    {
        var summary = new FingerprintSummary
        {
            TotalFindings = findings.Count,
            Confirmed = findings.Count(static f => f.Confidence == FindingConfidence.Confirmed),
            Likely = findings.Count(static f => f.Confidence == FindingConfidence.Likely),
            Possible = findings.Count(static f => f.Confidence == FindingConfidence.Possible),
            Informational = findings.Count(static f => f.Confidence == FindingConfidence.Informational),
            SourcesHit = findings.Select(static f => f.SourceId).Distinct(StringComparer.OrdinalIgnoreCase).Count(),
            SourcesChecked = sourcesChecked,
            SourcesBlocked = sourcesBlocked,
            RemovalActions = findings.Count(static f => f.OptOutUri is not null || f.Removal is not null),
            CompletedAt = DateTimeOffset.Now
        };

        foreach (var group in findings.GroupBy(static f => f.Category))
            summary.ByCategory[group.Key] = group.Count();

        return summary;
    }
}

public sealed class RemovalChecklistItem
{
    public required string FindingId { get; init; }
    public required string SourceName { get; init; }
    public Uri? OptOutUri { get; init; }
    public bool Completed { get; set; }
    public string Notes { get; set; } = "";
}
