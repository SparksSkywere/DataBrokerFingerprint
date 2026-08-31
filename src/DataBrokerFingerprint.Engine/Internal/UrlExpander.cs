namespace DataBrokerFingerprint.Engine;

internal static class UrlExpander
{
    public static Uri? TryExpand(string? template, SubjectProfile subject, QueryContext? extra = null)
    {
        if (string.IsNullOrWhiteSpace(template))
            return null;

        var expanded = template.Contains('?', StringComparison.Ordinal)
            ? QueryBuilder.ExpandEncoded(template, subject, extra)
            : QueryBuilder.Expand(template, subject, extra);

        if (string.IsNullOrWhiteSpace(expanded) || expanded.Contains('{', StringComparison.Ordinal))
            return null;

        if (!Uri.TryCreate(expanded, UriKind.Absolute, out var uri))
            return null;

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            return null;

        return uri;
    }
}
