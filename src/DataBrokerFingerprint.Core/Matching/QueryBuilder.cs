using System.Net;
using DataBrokerFingerprint.Core.Models;

namespace DataBrokerFingerprint.Core.Matching;

public static class QueryBuilder
{
    public static string Expand(string template, SubjectProfile subject, QueryContext? extra = null)
    {
        if (string.IsNullOrEmpty(template))
            return "";

        extra ??= QueryContext.From(subject);
        var result = template;
        foreach (var (token, value) in extra.Tokens)
            result = result.Replace("{" + token + "}", value, StringComparison.Ordinal);
        return result;
    }

    public static string ExpandEncoded(string template, SubjectProfile subject, QueryContext? extra = null)
    {
        extra ??= QueryContext.From(subject);
        var encoded = extra.WithEncodedValues();
        return Expand(template, subject, encoded);
    }
}

public sealed class QueryContext
{
    public Dictionary<string, string> Tokens { get; } = new(StringComparer.OrdinalIgnoreCase);

    public static QueryContext From(SubjectProfile subject, string? username = null, string? email = null, string? phone = null)
    {
        var first = subject.FirstName.Trim();
        var last = subject.LastName.Trim();
        var city = subject.City.Trim();
        var stateAbbr = UsStates.Abbreviation(subject.State);
        var stateFull = UsStates.FullName(subject.State);
        var chosenEmail = email ?? subject.NormalizedEmails().FirstOrDefault() ?? "";
        var chosenPhone = phone ?? subject.Phones.FirstOrDefault() ?? "";
        var chosenUser = username ?? subject.NormalizedUsernames().FirstOrDefault() ?? "";
        var digits = PhoneNormalizer.Digits(chosenPhone);

        var ctx = new QueryContext();
        ctx.Tokens["first"] = first.ToLowerInvariant();
        ctx.Tokens["last"] = last.ToLowerInvariant();
        ctx.Tokens["fn"] = first;
        ctx.Tokens["ln"] = last;
        ctx.Tokens["middle"] = subject.MiddleName.Trim().ToLowerInvariant();
        ctx.Tokens["First"] = NameNormalizer.TitleCase(first);
        ctx.Tokens["Last"] = NameNormalizer.TitleCase(last);
        ctx.Tokens["FIRST"] = first.ToUpperInvariant();
        ctx.Tokens["LAST"] = last.ToUpperInvariant();
        ctx.Tokens["first-last"] = NameNormalizer.Hyphenate($"{first} {last}");
        ctx.Tokens["first_last"] = NameNormalizer.Underscore($"{first} {last}");
        ctx.Tokens["city"] = city;
        ctx.Tokens["City"] = NameNormalizer.TitleCase(city);
        ctx.Tokens["city-hyphen"] = NameNormalizer.Hyphenate(city);
        ctx.Tokens["state"] = stateAbbr;
        ctx.Tokens["state-full"] = stateFull;
        ctx.Tokens["city-state"] = NameNormalizer.Hyphenate($"{city} {stateAbbr}");
        ctx.Tokens["zip"] = subject.PostalCode.Trim();
        ctx.Tokens["email"] = chosenEmail;
        ctx.Tokens["email-local"] = chosenEmail.Split('@')[0];
        ctx.Tokens["email-domain"] = chosenEmail.Contains('@') ? chosenEmail.Split('@')[1] : "";
        ctx.Tokens["phone"] = chosenPhone;
        ctx.Tokens["phone-digits"] = digits;
        ctx.Tokens["phone-dashed"] = PhoneNormalizer.Dashed(chosenPhone);
        ctx.Tokens["username"] = chosenUser;
        ctx.Tokens["q"] = string.Join(' ', new[] { first, last, city, stateAbbr }.Where(static s => s.Length > 0));
        return ctx;
    }

    public QueryContext WithEncodedValues()
    {
        var copy = new QueryContext();
        foreach (var (key, value) in Tokens)
            copy.Tokens[key] = Uri.EscapeDataString(value);
        return copy;
    }

    public string Encode(string value) => WebUtility.UrlEncode(value) ?? "";
}
