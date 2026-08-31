using AngleSharp.Html.Parser;

namespace DataBrokerFingerprint.Engine;

internal static class HtmlText
{
    public static (string Title, string Text) Extract(string? html, int maxChars = 8000)
    {
        if (string.IsNullOrWhiteSpace(html))
            return ("", "");

        try
        {
            var parser = new HtmlParser();
            using var document = parser.ParseDocument(html);
            var title = document.Title?.Trim() ?? "";
            var junk = document.QuerySelectorAll("script, style, noscript, template, svg");
            foreach (var node in junk.ToArray())
                node.Remove();

            var raw = document.Body?.TextContent ?? document.DocumentElement?.TextContent ?? "";
            var text = CollapseWhitespace(raw);
            if (text.Length > maxChars)
                text = text[..maxChars];
            return (title, text);
        }
        catch
        {
            var fallback = CollapseWhitespace(html);
            if (fallback.Length > maxChars)
                fallback = fallback[..maxChars];
            return ("", fallback);
        }
    }

    public static string CollapseWhitespace(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        var chars = new char[value.Length];
        var n = 0;
        var gap = false;
        foreach (var ch in value)
        {
            if (char.IsWhiteSpace(ch))
            {
                gap = true;
                continue;
            }

            if (gap && n > 0)
                chars[n++] = ' ';
            gap = false;
            chars[n++] = ch;
        }

        return new string(chars, 0, n);
    }
}
