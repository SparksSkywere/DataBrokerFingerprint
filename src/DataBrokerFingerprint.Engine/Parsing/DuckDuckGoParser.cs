using AngleSharp.Html.Parser;

namespace DataBrokerFingerprint.Engine;

internal sealed record DuckDuckGoHit(Uri Url, string Host, string Title, string Snippet);

internal static class DuckDuckGoParser
{
    public static IReadOnlyList<DuckDuckGoHit> Parse(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
            return [];

        try
        {
            var parser = new HtmlParser();
            using var document = parser.ParseDocument(html);
            var hits = new List<DuckDuckGoHit>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var anchors = document.QuerySelectorAll("a.result__a");
            if (anchors.Length == 0)
                anchors = document.QuerySelectorAll("a.result-link, h2.result__title a, .links_main a.result__a");

            foreach (var anchor in anchors)
            {
                var href = anchor.GetAttribute("href");
                var uri = Unwrap(href);
                if (uri is null)
                    continue;

                var host = uri.IdnHost;
                if (string.IsNullOrEmpty(host) || host.Contains("duckduckgo", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!seen.Add(uri.AbsoluteUri))
                    continue;

                var title = HtmlText.CollapseWhitespace(anchor.TextContent ?? "");
                var snippet = "";
                var parent = anchor.Closest(".result") ?? anchor.Closest(".web-result") ?? anchor.ParentElement;
                var snippetNode = parent?.QuerySelector(".result__snippet, a.result__snippet, .result__body");
                if (snippetNode is not null)
                    snippet = HtmlText.CollapseWhitespace(snippetNode.TextContent ?? "");

                hits.Add(new DuckDuckGoHit(uri, host, title, snippet));
            }

            return hits;
        }
        catch
        {
            return [];
        }
    }

    public static Uri? Unwrap(string? href)
    {
        if (string.IsNullOrWhiteSpace(href))
            return null;

        if (!Uri.TryCreate(href, UriKind.Absolute, out var uri)
            && !Uri.TryCreate(new Uri("https://html.duckduckgo.com/"), href, out uri))
            return null;

        var inner = ExtractUddg(uri);
        if (inner is not null)
            uri = inner;

        if (uri.Scheme is not ("http" or "https"))
            return null;
        if (uri.Host.Contains("duckduckgo", StringComparison.OrdinalIgnoreCase))
            return null;

        return uri;
    }

    private static Uri? ExtractUddg(Uri uri)
    {
        var query = uri.Query.TrimStart('?');
        if (query.Length == 0)
            return null;

        foreach (var part in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var idx = part.IndexOf('=');
            if (idx <= 0)
                continue;
            var key = part[..idx];
            if (!key.Equals("uddg", StringComparison.OrdinalIgnoreCase)
                && !key.Equals("u", StringComparison.OrdinalIgnoreCase))
                continue;

            var raw = Uri.UnescapeDataString(part[(idx + 1)..].Replace('+', ' '));
            if (Uri.TryCreate(raw, UriKind.Absolute, out var inner)
                && inner.Scheme is "http" or "https")
                return inner;
        }

        return null;
    }
}
