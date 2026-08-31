namespace DataBrokerFingerprint.Engine;

public sealed class ScanHttpResponse
{
    public int StatusCode { get; init; }
    public string Host { get; init; } = "";
    public string Body { get; init; } = "";
    public Uri? FinalUri { get; init; }
    public bool TimedOut { get; init; }
    public bool Blocked { get; init; }
    public string? BlockReason { get; init; }
}
