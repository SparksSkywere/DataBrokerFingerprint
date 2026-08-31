using System.Net;
using System.Text.RegularExpressions;
using DataBrokerFingerprint.Core.Models;

namespace DataBrokerFingerprint.Core.Privacy;

/// <summary>
/// Strips identifiers from anything that might leak into a window title, exception, or debug trace.
/// </summary>
public static partial class PrivacySanitizer
{
    public static string ExceptionMessage(Exception ex)
    {
        var raw = ex.GetBaseException().Message;
        return Strip(raw);
    }

    public static string Strip(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return "";

        var s = EmailRegex().Replace(text, "[email]");
        s = PhoneRegex().Replace(s, "[phone]");
        s = QueryStringRegex().Replace(s, "$1=[redacted]");
        return s.Length > 280 ? s[..280] + "…" : s;
    }

    public static string HostOnly(Uri? uri)
    {
        if (uri is null)
            return "";
        return uri.Host;
    }

    public static string HostOnly(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return "";
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.Host : "[url]";
    }

    public static bool ContainsSubject(string? text, SubjectProfile subject)
    {
        if (string.IsNullOrEmpty(text))
            return false;

        foreach (var name in subject.AllNames())
        {
            if (name.Length >= 5 && text.Contains(name, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        foreach (var email in subject.NormalizedEmails())
        {
            if (text.Contains(email, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        foreach (var phone in subject.DigitsPhones())
        {
            var compact = new string(text.Where(char.IsDigit).ToArray());
            if (compact.Contains(phone, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    public static string SafeWebException(HttpStatusCode status, string host) =>
        $"{(int)status} from {host}";

    [GeneratedRegex(@"[A-Z0-9._%+\-]+@[A-Z0-9.\-]+\.[A-Z]{2,}", RegexOptions.IgnoreCase)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"(?:\+?1[\s.\-]?)?(?:\(?\d{3}\)?[\s.\-]?)\d{3}[\s.\-]?\d{4}")]
    private static partial Regex PhoneRegex();

    [GeneratedRegex(@"([?&](?:q|query|name|email|phone|username|first|last|city)=)[^&\s]+", RegexOptions.IgnoreCase)]
    private static partial Regex QueryStringRegex();
}
