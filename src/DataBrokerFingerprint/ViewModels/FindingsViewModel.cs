using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using DataBrokerFingerprint.Core.Models;
using DataBrokerFingerprint.Core.Privacy;
using DataBrokerFingerprint.Helpers;

namespace DataBrokerFingerprint.ViewModels;

public sealed partial class FindingsViewModel : ObservableObject
{
    private readonly List<FindingRowViewModel> _all = [];

    public FindingsViewModel(MainViewModel shell)
    {
        Shell = shell;
    }

    public MainViewModel Shell { get; }

    public ObservableCollection<FindingRowViewModel> Visible { get; } = [];

    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private FindingRowViewModel? _selected;
    [ObservableProperty] private bool _hasScan;
    [ObservableProperty] private bool _hasFindings;
    [ObservableProperty] private string _emptyTitle = "No findings yet";
    [ObservableProperty] private string _emptyBody =
        "Complete your details, confirm consent, and start a fingerprint. Matches from this session will list here — they are not written to disk.";
    [ObservableProperty] private string _countCaption = "";

    public void Load(EphemeralSession session)
    {
        _all.Clear();
        Visible.Clear();
        Selected = null;

        var completed = session.Result.Phase is ScanPhase.Completed or ScanPhase.Failed or ScanPhase.Cancelling
            && !session.IsWiped;
        HasScan = completed;
        HasFindings = completed && session.Result.Findings.Count > 0;

        if (!completed)
        {
            EmptyTitle = "No findings yet";
            EmptyBody = "Complete your details, confirm consent, and start a fingerprint. Matches from this session will list here — they are not written to disk.";
            CountCaption = "";
            return;
        }

        foreach (var finding in session.Result.Findings)
            _all.Add(new FindingRowViewModel(finding));

        ApplyFilter();

        if (!HasFindings)
        {
            EmptyTitle = "Scan finished with no matches";
            EmptyBody = "No public listings were confirmed in this session. Brokers that require a browser or login are listed under Removal when a catalog opt-out exists.";
        }
    }

    public void Clear()
    {
        _all.Clear();
        Visible.Clear();
        Selected = null;
        SearchText = "";
        HasScan = false;
        HasFindings = false;
        CountCaption = "";
        EmptyTitle = "No findings yet";
        EmptyBody = "Complete your details, confirm consent, and start a fingerprint. Matches from this session will list here — they are not written to disk.";
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    partial void OnSelectedChanged(FindingRowViewModel? value) => Shell.OnFindingSelectionChanged();

    private void ApplyFilter()
    {
        Visible.Clear();
        var query = SearchText.Trim();
        IEnumerable<FindingRowViewModel> rows = _all;
        if (query.Length > 0)
        {
            rows = _all.Where(r =>
                r.Source.Contains(query, StringComparison.OrdinalIgnoreCase)
                || r.Title.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        foreach (var row in rows)
            Visible.Add(row);

        CountCaption = query.Length == 0
            ? $"{Visible.Count} finding(s) in this session"
            : $"{Visible.Count} of {_all.Count} matching “{query}”";

        if (Selected is not null && !Visible.Contains(Selected))
            Selected = Visible.FirstOrDefault();
        else if (Selected is null)
            Selected = Visible.FirstOrDefault();
    }
}

public sealed class FindingRowViewModel
{
    public FindingRowViewModel(Finding model)
    {
        Model = model;
    }

    public Finding Model { get; }
    public string Source => Model.SourceName;
    public string Category => DisplayNames.Category(Model.Category);
    public FindingConfidence Confidence => Model.Confidence;
    public string ConfidenceLabel => DisplayNames.Confidence(Model.Confidence);
    public string Title => Model.Title;
    public string Summary => Model.Summary;
    public string Matched => Model.MatchedAttributes.Count == 0
        ? "—"
        : string.Join(", ", Model.MatchedAttributes);
    public string Evidence => Model.Evidence.Count == 0
        ? "No extra evidence captured for this listing."
        : string.Join(Environment.NewLine, Model.Evidence);
    public string ListingHost => PrivacySanitizer.HostOnly(Model.ListingUri);
    public string ListingUrl => Model.ListingUri?.ToString() ?? "";
    public string OptOutUrl => Model.OptOutUri?.ToString() ?? "";
    public bool HasListing => Model.ListingUri is not null;
    public bool HasOptOut => Model.OptOutUri is not null;
    public bool HasBlockReason => !string.IsNullOrWhiteSpace(Model.BlockReason);
    public string BlockReason => Model.BlockReason ?? "";
}
