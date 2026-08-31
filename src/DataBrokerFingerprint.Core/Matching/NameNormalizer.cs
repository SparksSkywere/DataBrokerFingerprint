using System.Globalization;
using System.Text;

namespace DataBrokerFingerprint.Core.Matching;

public static class NameNormalizer
{
    public static string Fold(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "";

        var trimmed = value.Trim();
        var normalized = trimmed.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category == UnicodeCategory.NonSpacingMark)
                continue;
            if (char.IsLetterOrDigit(ch) || char.IsWhiteSpace(ch) || ch is '-' or '\'')
                sb.Append(char.ToLowerInvariant(ch));
        }

        return CollapseSpaces(sb.ToString());
    }

    public static string Hyphenate(string? value) =>
        Fold(value).Replace(' ', '-').Replace('\'', '\0').Replace("\0", "");

    public static string Underscore(string? value) =>
        Fold(value).Replace(' ', '_');

    public static string CollapseSpaces(string value)
    {
        var sb = new StringBuilder(value.Length);
        var gap = false;
        foreach (var ch in value)
        {
            if (char.IsWhiteSpace(ch))
            {
                gap = true;
                continue;
            }

            if (gap && sb.Length > 0)
                sb.Append(' ');
            gap = false;
            sb.Append(ch);
        }

        return sb.ToString();
    }

    public static string TitleCase(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "";
        var text = value.Trim();
        return char.ToUpperInvariant(text[0]) + text[1..].ToLowerInvariant();
    }
}
