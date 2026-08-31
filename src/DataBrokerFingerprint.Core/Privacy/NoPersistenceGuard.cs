namespace DataBrokerFingerprint.Core.Privacy;

/// <summary>
/// This app must not create an AppData/LocalAppData product folder or write subject data anywhere.
/// Theme, MRU, crash dumps of query strings, and search logs are all forbidden.
/// </summary>
public static class NoPersistenceGuard
{
    public static string ForbiddenRoamingFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Skywere Industries",
        "DataBrokerFingerprint");

    public static string ForbiddenLocalFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Skywere Industries",
        "DataBrokerFingerprint");

    /// <summary>
    /// Local build intermediates under %LOCALAPPDATA%\DataBrokerFingerprint\build are the compiler's
    /// output, not user data, and are allowed. Everything else under that product name is not.
    /// </summary>
    public static IReadOnlyList<string> ForbiddenDirectories() =>
    [
        ForbiddenRoamingFolder,
        ForbiddenLocalFolder,
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "DataBrokerFingerprint"),
        Path.Combine(Path.GetTempPath(), "DataBrokerFingerprint-session")
    ];

    public static IReadOnlyList<string> ExistingForbiddenPaths()
    {
        var hits = new List<string>();
        foreach (var dir in ForbiddenDirectories())
        {
            if (Directory.Exists(dir))
                hits.Add(dir);
        }
        return hits;
    }

    public static bool AppCreatedPersistence() => ExistingForbiddenPaths().Count > 0;
}
