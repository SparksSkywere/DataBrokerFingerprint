namespace DataBrokerFingerprint.Engine;

internal static class ListingDetector
{
    private static readonly string[] DefaultNegatives =
    [
        "no results", "0 results", "we could not find", "no people found",
        "no records found", "nobody found", "try another search", "no matches"
    ];

    public static Finding? TryCreate(
        SubjectProfile subject,
        BrokerDefinition broker,
        Uri listingUri,
        ScanHttpResponse response)
    {
        if (response.TimedOut)
        {
            return FindingFactory.PossibleListing(broker, subject, listingUri, "Timed out");
        }

        if (response.Blocked)
        {
            return FindingFactory.PossibleListing(
                broker,
                subject,
                listingUri,
                response.BlockReason ?? "Blocked");
        }

        var (title, text) = HtmlText.Extract(response.Body);
        var haystack = string.IsNullOrEmpty(title) ? text : title + " " + text;
        var negatives = broker.NegativeSignals.Count > 0 ? broker.NegativeSignals : DefaultNegatives;
        if (ContainsAny(haystack, negatives))
            return null;

        var matched = AttributeMatcher.MatchedInText(subject, haystack);
        var positiveHit = ContainsAny(haystack, broker.PositiveSignals);
        var fetchedOk = response.StatusCode is >= 200 and < 300;

        if (matched.Count == 0 && !positiveHit)
        {
            if (fetchedOk && LooksLikePersonProfile(title, listingUri, subject))
            {
                return FindingFactory.FromBroker(
                    broker,
                    subject,
                    FindingConfidence.Possible,
                    FindingFactory.TitleFor(FindingConfidence.Possible, broker.Name),
                    "The page looks like a person profile but identifiers were not confirmed in the text. Open it to verify.",
                    listingUri,
                    wasFetched: true);
            }

            return null;
        }

        var confidence = AttributeMatcher.FromSignals(
            fetched: fetchedOk,
            matched: matched,
            negativeHit: false,
            blocked: false);

        var evidence = Snippets(haystack, subject, broker.PositiveSignals);
        return FindingFactory.FromBroker(
            broker,
            subject,
            confidence,
            FindingFactory.TitleFor(confidence, broker.Name),
            "Public page text matched identifiers you entered. Review the listing and use the opt-out steps if it is yours.",
            listingUri,
            wasFetched: true,
            matched: matched,
            evidence: evidence);
    }

    private static bool LooksLikePersonProfile(string title, Uri uri, SubjectProfile subject)
    {
        var path = uri.AbsolutePath;
        if (path.Contains("/name/", StringComparison.OrdinalIgnoreCase)
            || path.Contains("/people/", StringComparison.OrdinalIgnoreCase)
            || path.Contains("/person", StringComparison.OrdinalIgnoreCase)
            || path.Contains("/profile", StringComparison.OrdinalIgnoreCase))
            return true;

        if (!subject.HasName)
            return false;

        var last = subject.LastName.Trim();
        if (last.Length < 2)
            return false;

        if (title.Contains(last, StringComparison.OrdinalIgnoreCase)
            || path.Contains(last, StringComparison.OrdinalIgnoreCase))
            return true;

        var hyphen = NameNormalizer.Hyphenate(last);
        return hyphen.Length >= 2 && path.Contains(hyphen, StringComparison.OrdinalIgnoreCase);
    }

    private static IReadOnlyList<string> Snippets(
        string text,
        SubjectProfile subject,
        IReadOnlyList<string> extraTerms)
    {
        var terms = new List<string>();
        if (subject.HasName)
        {
            terms.Add(subject.FullName);
            terms.Add(subject.LastName.Trim());
        }

        foreach (var term in extraTerms)
        {
            if (term.Length >= 3)
                terms.Add(term);
        }

        var snippets = new List<string>();
        foreach (var term in terms)
        {
            if (term.Length == 0)
                continue;

            var idx = text.IndexOf(term, StringComparison.OrdinalIgnoreCase);
            if (idx < 0)
                continue;

            var start = Math.Max(0, idx - 40);
            var length = Math.Min(180, text.Length - start);
            var snippet = HtmlText.CollapseWhitespace(text.Substring(start, length));
            if (snippet.Length == 0)
                continue;
            if (snippet.Length > 180)
                snippet = snippet[..180];

            if (!snippets.Exists(s => s.Equals(snippet, StringComparison.OrdinalIgnoreCase)))
                snippets.Add(snippet);
            if (snippets.Count >= 2)
                break;
        }

        return snippets;
    }

    private static bool ContainsAny(string haystack, IReadOnlyList<string> needles)
    {
        foreach (var needle in needles)
        {
            if (needle.Length > 0 && haystack.Contains(needle, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
