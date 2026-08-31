namespace DataBrokerFingerprint.Core.Models;

public sealed class ScanOptions
{
    public bool SearchPeopleSearch { get; set; } = true;
    public bool SearchDataBrokers { get; set; } = true;
    public bool SearchUsernames { get; set; } = true;
    public bool SearchEmailPresence { get; set; } = true;
    public bool SearchWeb { get; set; } = true;
    public bool SearchPhones { get; set; } = true;
    public bool SearchSocial { get; set; } = true;
    public bool SearchPublicRecords { get; set; } = true;

    /// <summary>Off by default: the email is sent to Have I Been Pwned if enabled.</summary>
    public bool SearchBreaches { get; set; }

    public int MaxConcurrency { get; set; } = 6;
    public int PerHostConcurrency { get; set; } = 2;
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(15);
    public TimeSpan PerHostSpacing { get; set; } = TimeSpan.FromMilliseconds(350);

    public bool ModuleEnabled(string moduleId) => moduleId switch
    {
        "people-search" => SearchPeopleSearch,
        "data-broker" => SearchDataBrokers,
        "username" => SearchUsernames,
        "email" => SearchEmailPresence,
        "web" => SearchWeb,
        "phone" => SearchPhones,
        "social" => SearchSocial,
        "breach" => SearchBreaches,
        "public-record" => SearchPublicRecords,
        _ => true
    };
}
