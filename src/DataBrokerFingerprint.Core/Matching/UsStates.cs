namespace DataBrokerFingerprint.Core.Matching;

public static class UsStates
{
    public static IReadOnlyDictionary<string, string> AbbreviationToName { get; } =
        Geography.Regions("US").ToDictionary(static r => r.Code, static r => r.Name, StringComparer.OrdinalIgnoreCase);

    public static string Abbreviation(string? state) => Geography.NormalizeRegion("US", state);

    public static string FullName(string? state) => Geography.RegionName("US", state);
}
