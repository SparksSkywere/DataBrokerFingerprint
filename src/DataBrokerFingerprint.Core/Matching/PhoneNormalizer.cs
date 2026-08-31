using System.Text;

namespace DataBrokerFingerprint.Core.Matching;

public static class PhoneNormalizer
{
    public static string Digits(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "";

        var sb = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            if (char.IsDigit(ch))
                sb.Append(ch);
        }

        var digits = sb.ToString();
        if (digits.Length == 11 && digits[0] == '1')
            digits = digits[1..];
        return digits;
    }

    public static string Dashed(string? value)
    {
        var d = Digits(value);
        if (d.Length == 10)
            return $"{d[..3]}-{d[3..6]}-{d[6..]}";
        return d;
    }

    public static string Dotted(string? value)
    {
        var d = Digits(value);
        if (d.Length == 10)
            return $"{d[..3]}.{d[3..6]}.{d[6..]}";
        return d;
    }

    public static string Parenthesized(string? value)
    {
        var d = Digits(value);
        if (d.Length == 10)
            return $"({d[..3]}) {d[3..6]}-{d[6..]}";
        return d;
    }
}
