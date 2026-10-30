using DataBrokerFingerprint.Core.Matching;

namespace DataBrokerFingerprint.Core.Models;

/// <summary>
/// In-memory identity used for one scan. Never serialize this type to disk.
/// SSN, full date of birth, driver's license, and financial numbers are intentionally omitted.
/// </summary>
public sealed class SubjectProfile
{
    public string FirstName { get; set; } = "";
    public string MiddleName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Suffix { get; set; } = "";
    public string MaidenName { get; set; } = "";
    public string City { get; set; } = "";
    public string State { get; set; } = "";
    public string PostalCode { get; set; } = "";
    public string Country { get; set; } = Geography.DefaultCountryCode();
    public int? BirthYear { get; set; }

    public List<string> Aliases { get; } = [];
    public List<string> Emails { get; } = [];
    public List<string> Phones { get; } = [];
    public List<string> Usernames { get; } = [];

    public bool HasName =>
        !string.IsNullOrWhiteSpace(FirstName) && !string.IsNullOrWhiteSpace(LastName);

    public bool HasLocation =>
        !string.IsNullOrWhiteSpace(City) || !string.IsNullOrWhiteSpace(State);

    public bool HasEmail => Emails.Any(static e => !string.IsNullOrWhiteSpace(e));
    public bool HasPhone => Phones.Any(static p => !string.IsNullOrWhiteSpace(p));
    public bool HasUsername => Usernames.Any(static u => !string.IsNullOrWhiteSpace(u));

    public bool HasMinimumIdentity => HasName || HasEmail || HasPhone || HasUsername;

    public string FullName
    {
        get
        {
            var parts = new[] { FirstName, MiddleName, LastName, Suffix }
                .Where(static s => !string.IsNullOrWhiteSpace(s));
            return string.Join(' ', parts);
        }
    }

    public IEnumerable<string> AllNames()
    {
        if (HasName)
            yield return FullName;
        if (!string.IsNullOrWhiteSpace(MaidenName) && !string.IsNullOrWhiteSpace(FirstName))
            yield return string.Join(' ', new[] { FirstName, MaidenName }.Where(static s => s.Length > 0));
        foreach (var alias in Aliases.Where(static a => !string.IsNullOrWhiteSpace(a)))
            yield return alias.Trim();
    }

    public IEnumerable<string> NormalizedEmails() =>
        Emails.Select(static e => e.Trim().ToLowerInvariant()).Where(static e => e.Contains('@')).Distinct();

    public IEnumerable<string> DigitsPhones() =>
        Phones.Select(p => PhoneNormalizer.Digits(p, Country)).Where(static p => p.Length >= 8).Distinct();

    public IEnumerable<string> NormalizedUsernames() =>
        Usernames.Select(static u => u.Trim().TrimStart('@')).Where(static u => u.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase);

    public SubjectProfile Clone()
    {
        var copy = new SubjectProfile
        {
            FirstName = FirstName,
            MiddleName = MiddleName,
            LastName = LastName,
            Suffix = Suffix,
            MaidenName = MaidenName,
            City = City,
            State = State,
            PostalCode = PostalCode,
            Country = Country,
            BirthYear = BirthYear
        };
        copy.Aliases.AddRange(Aliases);
        copy.Emails.AddRange(Emails);
        copy.Phones.AddRange(Phones);
        copy.Usernames.AddRange(Usernames);
        return copy;
    }

    public void Clear()
    {
        FirstName = "";
        MiddleName = "";
        LastName = "";
        Suffix = "";
        MaidenName = "";
        City = "";
        State = "";
        PostalCode = "";
        Country = Geography.DefaultCountryCode();
        BirthYear = null;
        Aliases.Clear();
        Emails.Clear();
        Phones.Clear();
        Usernames.Clear();
    }
}
