using DataBrokerFingerprint.Core.Models;

namespace DataBrokerFingerprint.Core.Catalog;

public sealed class BrokerDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required FindingCategory Category { get; init; }
    public string Homepage { get; init; } = "";
    public string SearchUrlTemplate { get; init; } = "";
    public string PhoneSearchUrlTemplate { get; init; } = "";
    public string EmailSearchUrlTemplate { get; init; } = "";
    public string OptOutUrl { get; init; } = "";
    public OptOutMethod OptOutMethod { get; init; } = OptOutMethod.WebForm;
    public IReadOnlyList<string> OptOutSteps { get; init; } = [];
    public string TypicalSla { get; init; } = "";
    public bool RequiresListingUrl { get; init; }
    public bool RequiresIdVerification { get; init; }
    public DetectionMode Detection { get; init; } = DetectionMode.HttpGetSignals;
    public IReadOnlyList<string> PositiveSignals { get; init; } = [];
    public IReadOnlyList<string> NegativeSignals { get; init; } = [];
    public IReadOnlyList<string> RequiredAttributes { get; init; } = ["name"];
    public bool RequiresJavaScript { get; init; }
    public string Notes { get; init; } = "";
    public int Priority { get; init; } = 50;
    public string Family { get; init; } = "";
}

public sealed class UsernameSiteDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string ProfileUrlTemplate { get; init; }
    public FindingCategory Category { get; init; } = FindingCategory.Username;
    public string Homepage { get; init; } = "";
    public string OptOutUrl { get; init; } = "";
    public IReadOnlyList<int> NotFoundStatus { get; init; } = [404];
    public IReadOnlyList<string> NotFoundBody { get; init; } = [];
    public IReadOnlyList<string> ExistsBody { get; init; } = [];
    public bool HeadOnly { get; init; }
    public int Priority { get; init; } = 50;
}
