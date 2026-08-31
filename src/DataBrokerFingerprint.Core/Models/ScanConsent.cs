namespace DataBrokerFingerprint.Core.Models;

public sealed class ScanConsent
{
    /// <summary>Required. The operator is looking up their own information (or has lawful authority).</summary>
    public bool IsSelfOrAuthorized { get; set; }

    /// <summary>
    /// Required. Third-party people-search and social sites will receive the identifiers entered,
    /// because that is how a listing check works. This app does not keep a copy.
    /// </summary>
    public bool UnderstandsThirdPartiesReceiveIdentifiers { get; set; }

    /// <summary>
    /// Optional. Have I Been Pwned will see the email address if breach checks are enabled.
    /// </summary>
    public bool AllowsBreachLookup { get; set; }

    public bool CanStartScan =>
        IsSelfOrAuthorized && UnderstandsThirdPartiesReceiveIdentifiers;

    public void Clear()
    {
        IsSelfOrAuthorized = false;
        UnderstandsThirdPartiesReceiveIdentifiers = false;
        AllowsBreachLookup = false;
    }
}
