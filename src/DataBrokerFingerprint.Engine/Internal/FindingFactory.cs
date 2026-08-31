namespace DataBrokerFingerprint.Engine;

internal static class FindingFactory
{
    public static string NewId() => Guid.NewGuid().ToString("n")[..12];

    public static Uri? TryHttp(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri))
            return null;
        return uri.Scheme is "http" or "https" ? uri : null;
    }

    public static Uri? TryLink(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri))
            return null;
        return uri.Scheme is "http" or "https" or "mailto" ? uri : null;
    }

    public static Finding FromBroker(
        BrokerDefinition broker,
        SubjectProfile subject,
        FindingConfidence confidence,
        string title,
        string summary,
        Uri? listingUri,
        bool wasFetched = false,
        string? blockReason = null,
        IReadOnlyList<string>? matched = null,
        IReadOnlyList<string>? evidence = null)
    {
        return new Finding
        {
            Id = NewId(),
            SourceId = broker.Id,
            SourceName = broker.Name,
            Category = broker.Category,
            Confidence = confidence,
            Title = title,
            Summary = summary,
            ListingUri = listingUri,
            OptOutUri = TryLink(broker.OptOutUrl),
            HomepageUri = TryHttp(broker.Homepage),
            MatchedAttributes = matched ?? [],
            Evidence = evidence ?? [],
            Removal = BrokerPlaybook.From(broker, subject),
            WasFetched = wasFetched,
            BlockReason = blockReason
        };
    }

    public static Finding PossibleListing(
        BrokerDefinition broker,
        SubjectProfile subject,
        Uri listingUri,
        string? blockReason = null)
    {
        var summary = blockReason is null
            ? "Open this page in your browser to verify whether a listing exists."
            : "The source blocked or challenged the automated check. Open the page in your browser to verify.";

        return FromBroker(
            broker,
            subject,
            FindingConfidence.Possible,
            $"Possible listing on {broker.Name}",
            summary,
            listingUri,
            wasFetched: false,
            blockReason: blockReason);
    }

    public static Finding OptOutAvailable(BrokerDefinition broker, SubjectProfile subject)
    {
        var listing = TryLink(broker.OptOutUrl) ?? TryHttp(broker.Homepage);
        return FromBroker(
            broker,
            subject,
            FindingConfidence.Informational,
            $"Opt-out available at {broker.Name}",
            "This company may hold a marketing or identity record even without a public people-search page. Use the official removal process.",
            listing);
    }

    public static string TitleFor(FindingConfidence confidence, string sourceName) =>
        confidence switch
        {
            FindingConfidence.Confirmed => $"Listing on {sourceName}",
            FindingConfidence.Likely => $"Likely listing on {sourceName}",
            FindingConfidence.Informational => $"Check {sourceName}",
            _ => $"Possible listing on {sourceName}"
        };
}
