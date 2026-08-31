using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using DataBrokerFingerprint.Core.Models;
using DataBrokerFingerprint.Core.Privacy;
using DataBrokerFingerprint.Helpers;

namespace DataBrokerFingerprint.ViewModels;

public sealed partial class FingerprintViewModel : ObservableObject
{
    public FingerprintViewModel(MainViewModel shell)
    {
        Shell = shell;
    }

    public MainViewModel Shell { get; }

    public ObservableCollection<CategoryCountViewModel> Categories { get; } = [];

    [ObservableProperty] private int _total;
    [ObservableProperty] private int _confirmed;
    [ObservableProperty] private int _likely;
    [ObservableProperty] private int _possible;
    [ObservableProperty] private int _informational;
    [ObservableProperty] private int _sourcesChecked;
    [ObservableProperty] private int _sourcesBlocked;
    [ObservableProperty] private int _removalActions;
    [ObservableProperty] private bool _hasSnapshot;
    [ObservableProperty] private bool _hasFindings;
    [ObservableProperty] private string _completedCaption = "";
    [ObservableProperty] private string _emptyTitle = "No fingerprint yet";
    [ObservableProperty] private string _emptyBody =
        "Run a scan after entering your details. The dashboard is a snapshot of this session only — nothing is saved when you close the app.";

    public void Refresh(EphemeralSession session)
    {
        var summary = session.Result.Summary;
        var completed = session.Result.Phase is ScanPhase.Completed or ScanPhase.Failed
            && !session.IsWiped;

        HasSnapshot = completed;
        HasFindings = completed && summary.TotalFindings > 0;
        Total = summary.TotalFindings;
        Confirmed = summary.Confirmed;
        Likely = summary.Likely;
        Possible = summary.Possible;
        Informational = summary.Informational;
        SourcesChecked = summary.SourcesChecked;
        SourcesBlocked = summary.SourcesBlocked;
        RemovalActions = summary.RemovalActions;
        CompletedCaption = summary.CompletedAt is { } at
            ? $"Snapshot taken {at:HH:mm} this session."
            : "This is a snapshot of this session only.";

        Categories.Clear();
        if (completed)
        {
            foreach (FindingCategory category in Enum.GetValues<FindingCategory>())
            {
                summary.ByCategory.TryGetValue(category, out var count);
                if (count > 0)
                    Categories.Add(new CategoryCountViewModel(DisplayNames.Category(category), count));
            }
        }

        if (!completed)
        {
            EmptyTitle = "No fingerprint yet";
            EmptyBody = "Run a scan after entering your details. The dashboard is a snapshot of this session only — nothing is saved when you close the app.";
        }
        else if (!HasFindings)
        {
            EmptyTitle = "No public listings matched";
            EmptyBody = "That is not a guarantee you are unlisted. Many brokers hide behind accounts, JavaScript, or paid walls. Use Removal for manual opt-out pages from the catalog.";
        }
    }

    public void Clear()
    {
        HasSnapshot = false;
        HasFindings = false;
        Total = Confirmed = Likely = Possible = Informational = 0;
        SourcesChecked = SourcesBlocked = RemovalActions = 0;
        CompletedCaption = "";
        Categories.Clear();
        EmptyTitle = "No fingerprint yet";
        EmptyBody = "Run a scan after entering your details. The dashboard is a snapshot of this session only — nothing is saved when you close the app.";
    }
}

public sealed class CategoryCountViewModel
{
    public CategoryCountViewModel(string name, int count)
    {
        Name = name;
        Count = count;
    }

    public string Name { get; }
    public int Count { get; }
}
