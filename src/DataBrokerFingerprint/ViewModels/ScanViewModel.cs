using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using DataBrokerFingerprint.Core.Models;
using DataBrokerFingerprint.Core.Privacy;
using DataBrokerFingerprint.Engine;

namespace DataBrokerFingerprint.ViewModels;

public sealed partial class ScanViewModel : ObservableObject
{
    public ScanViewModel(MainViewModel shell)
    {
        Shell = shell;
    }

    public MainViewModel Shell { get; }

    public ObservableCollection<ScanModuleCardViewModel> Modules { get; } = [];
    public ObservableCollection<string> ProgressLog { get; } = [];

    [ObservableProperty] private double _percent;
    [ObservableProperty] private string _currentMessage = "No scan has run in this session.";
    [ObservableProperty] private bool _isGated = true;
    [ObservableProperty] private string _gateMessage =
        "Enter your details and confirm consent before starting a scan. Third-party sites will receive the identifiers you type.";
    [ObservableProperty] private bool _hasProgress;

    public void LoadModules(IEnumerable<IScanModule> modules)
    {
        Modules.Clear();
        foreach (var module in modules)
            Modules.Add(ScanModuleCardViewModel.From(module));
    }

    public void RefreshGate(EphemeralSession session)
    {
        IsGated = !session.Consent.CanStartScan || !session.Subject.HasMinimumIdentity;
        if (session.IsWiped)
            GateMessage = "This session was wiped. Enter new details to scan again.";
        else if (!session.Consent.CanStartScan)
            GateMessage = "Both consent checkboxes on Your details are required before a scan can start.";
        else if (!session.Subject.HasMinimumIdentity)
            GateMessage = "Add a name, email, phone, or username on Your details. A scan needs at least one identifier.";
        else
            GateMessage = "Ready to fingerprint public listings.";
    }

    public void ResetForRun(EphemeralSession session)
    {
        ProgressLog.Clear();
        HasProgress = false;
        Percent = 0;
        CurrentMessage = "Starting scan…";
        RefreshGate(session);

        foreach (var card in Modules)
        {
            if (session.Options.ModuleEnabled(card.Id)
                && card.CanRun(session.Subject, session.Options, session.Consent))
                card.MarkQueued();
            else
                card.MarkSkipped("Turned off or missing required identifiers.");
        }
    }

    public void ApplyProgress(ScanProgress progress)
    {
        HasProgress = true;
        Percent = progress.Percent;
        CurrentMessage = PrivacySanitizer.Strip(progress.Message);
        ProgressLog.Insert(0, Format(progress));
        while (ProgressLog.Count > 250)
            ProgressLog.RemoveAt(ProgressLog.Count - 1);

        var card = Modules.FirstOrDefault(m =>
            string.Equals(m.Id, progress.ModuleId, StringComparison.OrdinalIgnoreCase)
            || string.Equals(m.Name, progress.ModuleDisplayName, StringComparison.OrdinalIgnoreCase));

        if (card is null)
            return;

        if (progress.IsError)
            card.MarkError(progress.Message);
        else if (progress.TotalUnits > 0 && progress.CompletedUnits >= progress.TotalUnits)
            card.MarkDone(progress.Message);
        else
            card.MarkRunning(progress.Message);
    }

    public void MarkFinished(bool cancelled)
    {
        foreach (var card in Modules)
        {
            if (card.IsQueued || card.IsRunning)
                card.MarkDone(cancelled ? "Stopped" : "Finished");
        }

        if (!cancelled && string.IsNullOrWhiteSpace(CurrentMessage))
            CurrentMessage = "Scan finished.";
        Percent = cancelled ? Percent : 100;
    }

    public void Clear()
    {
        ProgressLog.Clear();
        HasProgress = false;
        Percent = 0;
        CurrentMessage = "No scan has run in this session.";
        foreach (var card in Modules)
            card.MarkIdle();
    }

    private static string Format(ScanProgress progress)
    {
        var source = string.IsNullOrWhiteSpace(progress.SourceDisplayName)
            ? progress.ModuleDisplayName
            : progress.SourceDisplayName;
        return PrivacySanitizer.Strip($"{source}: {progress.Message}");
    }
}

public sealed partial class ScanModuleCardViewModel : ObservableObject
{
    private readonly IScanModule _module;

    private ScanModuleCardViewModel(IScanModule module)
    {
        _module = module;
        Id = module.Id;
        Name = module.DisplayName;
        Description = module.Description;
    }

    public string Id { get; }
    public string Name { get; }
    public string Description { get; }

    public bool CanRun(SubjectProfile subject, ScanOptions options, ScanConsent consent) =>
        _module.CanRun(subject, options, consent);

    [ObservableProperty] private string _status = "Idle";
    [ObservableProperty] private string _detail = "";
    [ObservableProperty] private bool _isIdle = true;
    [ObservableProperty] private bool _isQueued;
    [ObservableProperty] private bool _isRunning;
    [ObservableProperty] private bool _isDone;
    [ObservableProperty] private bool _isSkipped;
    [ObservableProperty] private bool _isError;

    public static ScanModuleCardViewModel From(IScanModule module) => new(module);

    public void MarkIdle() => Set("Idle", "", idle: true);
    public void MarkQueued() => Set("Queued", "Waiting", queued: true);
    public void MarkRunning(string detail) => Set("Running", detail, running: true);
    public void MarkDone(string detail) => Set("Done", detail, done: true);
    public void MarkSkipped(string detail) => Set("Skipped", detail, skipped: true);
    public void MarkError(string detail) => Set("Error", detail, error: true);

    private void Set(string status, string detail, bool idle = false, bool queued = false, bool running = false,
        bool done = false, bool skipped = false, bool error = false)
    {
        Status = status;
        Detail = detail;
        IsIdle = idle;
        IsQueued = queued;
        IsRunning = running;
        IsDone = done;
        IsSkipped = skipped;
        IsError = error;
    }

}
