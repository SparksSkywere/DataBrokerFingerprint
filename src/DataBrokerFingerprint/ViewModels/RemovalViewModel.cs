using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using DataBrokerFingerprint.Core.Models;
using DataBrokerFingerprint.Core.Privacy;

namespace DataBrokerFingerprint.ViewModels;

public sealed partial class RemovalViewModel : ObservableObject
{
    public RemovalViewModel(MainViewModel shell)
    {
        Shell = shell;
    }

    public MainViewModel Shell { get; }

    public ObservableCollection<ChecklistItemViewModel> Items { get; } = [];

    [ObservableProperty] private ChecklistItemViewModel? _selected;
    [ObservableProperty] private bool _hasItems;
    [ObservableProperty] private string _emptyTitle = "No removal steps yet";
    [ObservableProperty] private string _emptyBody =
        "After a scan, each listing with an opt-out page or playbook appears here. Checkboxes stay in RAM for this session only.";
    [ObservableProperty] private string _progressCaption = "";

    public void Load(EphemeralSession session)
    {
        Items.Clear();
        Selected = null;

        var map = session.Result.Findings.ToDictionary(static f => f.Id, StringComparer.OrdinalIgnoreCase);
        foreach (var item in session.RemovalChecklist)
        {
            map.TryGetValue(item.FindingId, out var finding);
            Items.Add(new ChecklistItemViewModel(item, finding, OnItemChanged));
        }

        HasItems = Items.Count > 0;
        Selected = Items.FirstOrDefault();
        UpdateProgress();

        if (!session.IsWiped && session.Result.Phase is ScanPhase.Completed or ScanPhase.Failed && !HasItems)
        {
            EmptyTitle = "No automated opt-outs in this snapshot";
            EmptyBody = "Some brokers only accept mailed forms or in-account requests. Export the report if you want a copy of what this session found, then wipe.";
        }
        else if (!HasItems)
        {
            EmptyTitle = "No removal steps yet";
            EmptyBody = "After a scan, each listing with an opt-out page or playbook appears here. Checkboxes stay in RAM for this session only.";
        }
    }

    public void Clear()
    {
        Items.Clear();
        Selected = null;
        HasItems = false;
        ProgressCaption = "";
        EmptyTitle = "No removal steps yet";
        EmptyBody = "After a scan, each listing with an opt-out page or playbook appears here. Checkboxes stay in RAM for this session only.";
    }

    partial void OnSelectedChanged(ChecklistItemViewModel? value) => Shell.OnFindingSelectionChanged();

    private void OnItemChanged() => UpdateProgress();

    private void UpdateProgress()
    {
        if (Items.Count == 0)
        {
            ProgressCaption = "";
            return;
        }

        var done = Items.Count(static i => i.Completed);
        ProgressCaption = $"{done} of {Items.Count} marked done this session";
    }
}

public sealed partial class ChecklistItemViewModel : ObservableObject
{
    private readonly RemovalChecklistItem _model;
    private readonly Action _changed;

    public ChecklistItemViewModel(RemovalChecklistItem model, Finding? finding, Action changed)
    {
        _model = model;
        Finding = finding;
        _changed = changed;
        _completed = model.Completed;
        _notes = model.Notes;
    }

    public Finding? Finding { get; }
    public string SourceName => _model.SourceName;
    public string Title => Finding?.Title ?? _model.SourceName;
    public Uri? OptOutUri => _model.OptOutUri ?? Finding?.OptOutUri;
    public bool HasOptOut => OptOutUri is not null;
    public IReadOnlyList<string> Steps => Finding?.Removal?.Steps ?? [];
    public bool HasSteps => Steps.Count > 0;
    public string TypicalSla => string.IsNullOrWhiteSpace(Finding?.Removal?.TypicalSla)
        ? "Typical processing time is not published. Recheck in about a week."
        : Finding!.Removal!.TypicalSla;
    public bool RequiresIdVerification => Finding?.Removal?.RequiresIdVerification ?? false;
    public bool RequiresListingUrl => Finding?.Removal?.RequiresListingUrl ?? false;
    public string Method => Finding?.Removal?.Method.ToString() ?? "Unknown";
    public string IdNote => RequiresIdVerification
        ? "This broker often asks for identity verification (photo ID is common). That happens on their site, not in this app."
        : "This broker’s listed playbook does not call for ID verification, but they may still email a confirmation link.";
    public string ListingNote => RequiresListingUrl
        ? "Paste the listing URL from the finding when the form asks for it."
        : "Search for your record on their opt-out page if a listing URL is not required.";

    [ObservableProperty] private bool _completed;
    [ObservableProperty] private string _notes = "";

    partial void OnCompletedChanged(bool value)
    {
        _model.Completed = value;
        _changed();
    }

    partial void OnNotesChanged(string value) => _model.Notes = value ?? "";
}
