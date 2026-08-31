namespace DataBrokerFingerprint.Core.Models;

public sealed class Finding
{
    public required string Id { get; init; }
    public required string SourceId { get; init; }
    public required string SourceName { get; init; }
    public required FindingCategory Category { get; init; }
    public required FindingConfidence Confidence { get; init; }
    public required string Title { get; init; }
    public string Summary { get; init; } = "";
    public Uri? ListingUri { get; init; }
    public Uri? OptOutUri { get; init; }
    public Uri? HomepageUri { get; init; }
    public IReadOnlyList<string> MatchedAttributes { get; init; } = [];
    public IReadOnlyList<string> Evidence { get; init; } = [];
    public RemovalPlaybook? Removal { get; init; }
    public bool WasFetched { get; init; }
    public string? BlockReason { get; init; }
    public DateTimeOffset DiscoveredAt { get; init; } = DateTimeOffset.Now;
}

public sealed class RemovalPlaybook
{
    public required OptOutMethod Method { get; init; }
    public string OptOutUrl { get; init; } = "";
    public IReadOnlyList<string> Steps { get; init; } = [];
    public string? EmailTo { get; init; }
    public string? EmailSubject { get; init; }
    public string? EmailBody { get; init; }
    public string TypicalSla { get; init; } = "";
    public bool RequiresListingUrl { get; init; }
    public bool RequiresIdVerification { get; init; }
    public bool RecheckLater { get; init; } = true;
}
