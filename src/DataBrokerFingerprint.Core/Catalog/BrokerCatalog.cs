using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using DataBrokerFingerprint.Core.Models;

namespace DataBrokerFingerprint.Core.Catalog;

public sealed class BrokerCatalog
{
    public IReadOnlyList<BrokerDefinition> Brokers { get; }
    public IReadOnlyList<UsernameSiteDefinition> UsernameSites { get; }

    public BrokerCatalog(IEnumerable<BrokerDefinition> brokers, IEnumerable<UsernameSiteDefinition> usernameSites)
    {
        Brokers = brokers.OrderBy(static b => b.Priority).ThenBy(static b => b.Name).ToArray();
        UsernameSites = usernameSites.OrderBy(static s => s.Priority).ThenBy(static s => s.Name).ToArray();
    }

    public IEnumerable<BrokerDefinition> ForCategory(FindingCategory category) =>
        Brokers.Where(b => b.Category == category);

    public IEnumerable<BrokerDefinition> Probeable =>
        Brokers.Where(static b => b.Detection is DetectionMode.HttpGetSignals or DetectionMode.WebIndex or DetectionMode.UrlConstruct);

    public static BrokerCatalog LoadEmbedded()
    {
        var assembly = typeof(BrokerCatalog).Assembly;
        var brokers = Read<CatalogFile>(assembly, "brokers.json").Brokers.Select(MapBroker).ToArray();
        var users = Read<UsernameFile>(assembly, "usernames.json").Sites.Select(MapUsername).ToArray();
        return new BrokerCatalog(brokers, users);
    }

    private static T Read<T>(Assembly assembly, string fileName)
    {
        var name = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith(fileName, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Embedded catalog '{fileName}' is missing.");

        using var stream = assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Could not open '{fileName}'.");
        using var reader = new StreamReader(stream);
        var json = reader.ReadToEnd();
        return JsonSerializer.Deserialize<T>(json, JsonOptions)
            ?? throw new InvalidOperationException($"Catalog '{fileName}' deserialized to null.");
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private static BrokerDefinition MapBroker(BrokerJson b) => new()
    {
        Id = b.Id,
        Name = b.Name,
        Category = ParseCategory(b.Category),
        Homepage = b.Homepage ?? "",
        SearchUrlTemplate = b.SearchUrlTemplate ?? "",
        PhoneSearchUrlTemplate = b.PhoneSearchUrlTemplate ?? "",
        EmailSearchUrlTemplate = b.EmailSearchUrlTemplate ?? "",
        OptOutUrl = b.OptOutUrl ?? "",
        OptOutMethod = ParseMethod(b.OptOutMethod),
        OptOutSteps = b.OptOutSteps ?? [],
        TypicalSla = b.TypicalSla ?? "",
        RequiresListingUrl = b.RequiresListingUrl,
        RequiresIdVerification = b.RequiresIdVerification,
        Detection = ParseDetection(b.Detection),
        PositiveSignals = b.PositiveSignals ?? [],
        NegativeSignals = b.NegativeSignals ?? [.. DefaultNegatives],
        RequiredAttributes = b.RequiredAttributes ?? ["name"],
        RequiresJavaScript = b.RequiresJavaScript,
        Notes = b.Notes ?? "",
        Priority = b.Priority == 0 ? 50 : b.Priority,
        Family = b.Family ?? "",
        Countries = MapCountries(b)
    };

    private static UsernameSiteDefinition MapUsername(UsernameJson s) => new()
    {
        Id = s.Id,
        Name = s.Name,
        ProfileUrlTemplate = s.ProfileUrlTemplate,
        Category = ParseCategory(s.Category ?? "username"),
        Homepage = s.Homepage ?? "",
        OptOutUrl = s.OptOutUrl ?? "",
        NotFoundStatus = s.NotFoundStatus ?? [404],
        NotFoundBody = s.NotFoundBody ?? [],
        ExistsBody = s.ExistsBody ?? [],
        HeadOnly = s.HeadOnly,
        Priority = s.Priority == 0 ? 50 : s.Priority
    };

    public IEnumerable<BrokerDefinition> ForCountry(string? country, FindingCategory? category = null)
    {
        var q = Brokers.AsEnumerable();
        if (category is { } cat)
            q = q.Where(b => b.Category == cat);
        return q.Where(b => b.AppliesTo(country));
    }

    public string? OptOutUrlForHost(string? host)
    {
        var key = NormalizeHost(host);
        if (key.Length == 0)
            return null;

        foreach (var broker in Brokers)
        {
            if (HostOf(broker.Homepage) == key || HostOf(broker.OptOutUrl) == key || HostOf(broker.SearchUrlTemplate) == key)
                return string.IsNullOrWhiteSpace(broker.OptOutUrl) ? null : broker.OptOutUrl;
        }

        foreach (var site in UsernameSites)
        {
            if (HostOf(site.Homepage) == key || HostOf(site.ProfileUrlTemplate) == key || HostOf(site.OptOutUrl) == key)
                return string.IsNullOrWhiteSpace(site.OptOutUrl) ? null : site.OptOutUrl;
        }

        return null;
    }

    private static string[] MapCountries(BrokerJson b)
    {
        if (b.Countries is { Count: > 0 })
            return [.. b.Countries.Select(static c => c.Trim().ToUpperInvariant()).Where(static c => c.Length > 0)];

        var category = (b.Category ?? "").Trim();
        if (category.Equals("peopleSearch", StringComparison.OrdinalIgnoreCase)
            || category.Equals("publicRecord", StringComparison.OrdinalIgnoreCase))
            return ["US"];

        return [];
    }

    private static string? HostOf(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return null;

        var candidate = url.Contains('{', StringComparison.Ordinal)
            ? System.Text.RegularExpressions.Regex.Replace(url, "\\{[^}]+\\}", "x")
            : url.Trim();

        return Uri.TryCreate(candidate, UriKind.Absolute, out var uri)
            ? NormalizeHost(uri.Host)
            : null;
    }

    public static string NormalizeHost(string? host)
    {
        if (string.IsNullOrWhiteSpace(host))
            return "";
        var h = host.Trim().TrimEnd('.').ToLowerInvariant();
        if (h.StartsWith("www.", StringComparison.Ordinal) && h.Length > 4)
            h = h[4..];
        return h;
    }

    private static FindingCategory ParseCategory(string? value) =>
        Enum.TryParse<FindingCategory>(value, true, out var cat) ? cat : FindingCategory.Other;

    private static OptOutMethod ParseMethod(string? value) =>
        Enum.TryParse<OptOutMethod>(value, true, out var method) ? method : OptOutMethod.WebForm;

    private static DetectionMode ParseDetection(string? value) =>
        Enum.TryParse<DetectionMode>(value, true, out var mode) ? mode : DetectionMode.HttpGetSignals;

    private static readonly string[] DefaultNegatives =
    [
        "no results", "0 results", "we could not find", "no people found",
        "no records found", "nobody found", "try another search", "no matches"
    ];

    private sealed class CatalogFile
    {
        public List<BrokerJson> Brokers { get; set; } = [];
    }

    private sealed class UsernameFile
    {
        public List<UsernameJson> Sites { get; set; } = [];
    }

    private sealed class BrokerJson
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Category { get; set; } = "peopleSearch";
        public string? Homepage { get; set; }
        public string? SearchUrlTemplate { get; set; }
        public string? PhoneSearchUrlTemplate { get; set; }
        public string? EmailSearchUrlTemplate { get; set; }
        public string? OptOutUrl { get; set; }
        public string? OptOutMethod { get; set; }
        public List<string>? OptOutSteps { get; set; }
        public string? TypicalSla { get; set; }
        public bool RequiresListingUrl { get; set; }
        public bool RequiresIdVerification { get; set; }
        public string? Detection { get; set; }
        public List<string>? PositiveSignals { get; set; }
        public List<string>? NegativeSignals { get; set; }
        public List<string>? RequiredAttributes { get; set; }
        public bool RequiresJavaScript { get; set; }
        public string? Notes { get; set; }
        public int Priority { get; set; }
        public string? Family { get; set; }
        public List<string>? Countries { get; set; }
    }

    private sealed class UsernameJson
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string ProfileUrlTemplate { get; set; } = "";
        public string? Category { get; set; }
        public string? Homepage { get; set; }
        public string? OptOutUrl { get; set; }
        public List<int>? NotFoundStatus { get; set; }
        public List<string>? NotFoundBody { get; set; }
        public List<string>? ExistsBody { get; set; }
        public bool HeadOnly { get; set; }
        public int Priority { get; set; }
    }
}
