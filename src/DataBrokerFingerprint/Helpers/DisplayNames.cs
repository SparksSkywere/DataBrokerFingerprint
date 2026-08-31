using DataBrokerFingerprint.Core.Models;

namespace DataBrokerFingerprint.Helpers;

internal static class DisplayNames
{
    public static string Category(FindingCategory category) => category switch
    {
        FindingCategory.PeopleSearch => "People search",
        FindingCategory.DataBroker => "Data broker",
        FindingCategory.Social => "Social",
        FindingCategory.Username => "Username",
        FindingCategory.Email => "Email",
        FindingCategory.Phone => "Phone",
        FindingCategory.Breach => "Breach",
        FindingCategory.PublicRecord => "Public record",
        FindingCategory.WebMention => "Web mention",
        _ => "Other"
    };

    public static string Confidence(FindingConfidence confidence) => confidence switch
    {
        FindingConfidence.Confirmed => "Confirmed",
        FindingConfidence.Likely => "Likely",
        FindingConfidence.Possible => "Possible",
        _ => "Info"
    };
}
