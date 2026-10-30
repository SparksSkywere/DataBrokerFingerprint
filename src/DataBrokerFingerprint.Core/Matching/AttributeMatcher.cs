using DataBrokerFingerprint.Core.Catalog;
using DataBrokerFingerprint.Core.Models;

namespace DataBrokerFingerprint.Core.Matching;

public static class AttributeMatcher
{
    public static bool HasRequired(SubjectProfile subject, BrokerDefinition broker)
    {
        foreach (var attr in broker.RequiredAttributes)
        {
            if (!Has(subject, attr))
                return false;
        }
        return true;
    }

    public static bool Has(SubjectProfile subject, string attribute) =>
        attribute.ToLowerInvariant() switch
        {
            "name" => subject.HasName,
            "city" => !string.IsNullOrWhiteSpace(subject.City),
            "state" => !string.IsNullOrWhiteSpace(subject.State),
            "location" => subject.HasLocation,
            "email" => subject.HasEmail,
            "phone" => subject.HasPhone,
            "username" => subject.HasUsername,
            _ => true
        };

    public static IReadOnlyList<string> MatchedInText(SubjectProfile subject, string? text)
    {
        if (string.IsNullOrEmpty(text))
            return [];

        var hits = new List<string>();
        var folded = NameNormalizer.Fold(text);

        if (subject.HasName)
        {
            var first = NameNormalizer.Fold(subject.FirstName);
            var last = NameNormalizer.Fold(subject.LastName);
            if (first.Length > 1 && last.Length > 1 && folded.Contains(first) && folded.Contains(last))
                hits.Add("name");
        }

        if (!string.IsNullOrWhiteSpace(subject.City) &&
            folded.Contains(NameNormalizer.Fold(subject.City)))
            hits.Add("city");

        var stateAbbr = Geography.NormalizeRegion(subject.Country, subject.State);
        if (stateAbbr.Length is >= 2 and <= 3 &&
            text.Contains(stateAbbr, StringComparison.OrdinalIgnoreCase))
            hits.Add("state");

        var countryName = Geography.CountryName(subject.Country);
        if (countryName.Length > 3 &&
            folded.Contains(NameNormalizer.Fold(countryName)))
            hits.Add("country");

        foreach (var email in subject.NormalizedEmails())
        {
            if (text.Contains(email, StringComparison.OrdinalIgnoreCase))
                hits.Add("email");
        }

        var textDigits = new string(text.Where(char.IsDigit).ToArray());
        foreach (var phone in subject.DigitsPhones())
        {
            if (phone.Length >= 8 && textDigits.Contains(phone, StringComparison.Ordinal))
                hits.Add("phone");
        }

        foreach (var username in subject.NormalizedUsernames())
        {
            if (username.Length >= 3 && text.Contains(username, StringComparison.OrdinalIgnoreCase))
                hits.Add("username");
        }

        return hits.Distinct().ToArray();
    }

    public static FindingConfidence FromSignals(bool fetched, IReadOnlyList<string> matched, bool negativeHit, bool blocked)
    {
        if (blocked)
            return FindingConfidence.Possible;
        if (negativeHit)
            return FindingConfidence.Informational;
        if (!fetched)
            return matched.Count >= 2 ? FindingConfidence.Possible : FindingConfidence.Informational;
        if (matched.Contains("name") && (matched.Contains("city") || matched.Contains("state") || matched.Contains("phone") || matched.Contains("email")))
            return FindingConfidence.Confirmed;
        if (matched.Contains("name") || matched.Contains("email") || matched.Contains("phone") || matched.Contains("username"))
            return FindingConfidence.Likely;
        return FindingConfidence.Possible;
    }
}
