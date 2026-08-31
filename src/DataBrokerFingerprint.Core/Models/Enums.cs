namespace DataBrokerFingerprint.Core.Models;

public enum FindingCategory
{
    PeopleSearch,
    DataBroker,
    Social,
    Username,
    Email,
    Phone,
    Breach,
    PublicRecord,
    WebMention,
    Other
}

public enum FindingConfidence
{
    Confirmed,
    Likely,
    Possible,
    Informational
}

public enum OptOutMethod
{
    WebForm,
    Email,
    Mail,
    Account,
    BrowserAssist,
    Unknown
}

public enum DetectionMode
{
    HttpGetSignals,
    UrlConstruct,
    WebIndex,
    UsernameStatus,
    Gravatar,
    OpenBrowser
}

public enum ScanPhase
{
    Idle,
    Running,
    Cancelling,
    Completed,
    Failed,
    Wiped
}
