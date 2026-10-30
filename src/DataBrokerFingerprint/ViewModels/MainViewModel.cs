using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataBrokerFingerprint.Core;
using DataBrokerFingerprint.Core.Models;
using DataBrokerFingerprint.Core.Privacy;
using DataBrokerFingerprint.Core.Reporting;
using DataBrokerFingerprint.Engine;
using DataBrokerFingerprint.Helpers;
using Microsoft.Win32;

namespace DataBrokerFingerprint.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly ScanOrchestrator _orchestrator;
    private CancellationTokenSource? _cts;
    private bool _exitConfirmed;

    public MainViewModel(EphemeralSession session, ScanOrchestrator orchestrator)
    {
        Session = session;
        _orchestrator = orchestrator;

        Welcome = new WelcomeViewModel(this);
        Subject = new SubjectViewModel(this, session);
        Scan = new ScanViewModel(this);
        Fingerprint = new FingerprintViewModel(this);
        Findings = new FindingsViewModel(this);
        Removal = new RemovalViewModel(this);
        Wipe = new WipeViewModel(this);

        Scan.LoadModules(orchestrator.Modules);
        Scan.RefreshGate(session);

        NavItems.Add(new NavItemViewModel(AppModule.Welcome, "Welcome", "⌂"));
        NavItems.Add(new NavItemViewModel(AppModule.Subject, "Your details", "✎"));
        NavItems.Add(new NavItemViewModel(AppModule.Scan, "Scan", "◎"));
        NavItems.Add(new NavItemViewModel(AppModule.Fingerprint, "Fingerprint", "◉"));
        NavItems.Add(new NavItemViewModel(AppModule.Findings, "Findings", "☰"));
        NavItems.Add(new NavItemViewModel(AppModule.Removal, "Removal", "☐"));
        NavItems.Add(new NavItemViewModel(AppModule.Wipe, "Wipe", "⌫"));

        SelectedNav = NavItems[0];
        RefreshStatus();
    }

    public EphemeralSession Session { get; private set; }

    public ObservableCollection<NavItemViewModel> NavItems { get; } = [];

    public WelcomeViewModel Welcome { get; }
    public SubjectViewModel Subject { get; }
    public ScanViewModel Scan { get; }
    public FingerprintViewModel Fingerprint { get; }
    public FindingsViewModel Findings { get; }
    public RemovalViewModel Removal { get; }
    public WipeViewModel Wipe { get; }

    [ObservableProperty] private NavItemViewModel? _selectedNav;
    [ObservableProperty] private object? _currentModule;
    [ObservableProperty] private string _statusText = "Ready";
    [ObservableProperty] private string _summaryText = "";
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private double _progressValue;
    [ObservableProperty] private bool _isProgressIndeterminate;
    [ObservableProperty] private bool _hasCompletedScan;

    public bool CanStartScan => CanExecuteStartScan();

    private bool CanExecuteStartScan() =>
        !IsBusy
        && !Session.IsWiped
        && Session.Consent.CanStartScan
        && Session.Subject.HasMinimumIdentity;

    private bool CanExecuteExport() => HasCompletedScan && !Session.IsWiped && !IsBusy;

    private bool CanExecuteOpenListing() => CurrentFinding?.ListingUri is not null;

    private bool CanExecuteOpenOptOut() =>
        CurrentFinding?.OptOutUri is not null || CurrentChecklist?.HasOptOut == true;

    private bool CanExecuteCopyTemplate() =>
        CurrentFinding is not null || CurrentChecklist?.Finding is not null;

    private Finding? CurrentFinding =>
        Findings.Selected?.Model ?? Removal.Selected?.Finding;

    private ChecklistItemViewModel? CurrentChecklist => Removal.Selected;

    public void GoTo(AppModule module)
    {
        var nav = NavItems.FirstOrDefault(n => n.Module == module);
        if (nav is not null)
            SelectedNav = nav;
    }

    public void OnIdentityChanged()
    {
        Scan.RefreshGate(Session);
        StartScanCommand.NotifyCanExecuteChanged();
        RefreshStatus();
    }

    public void OnFindingSelectionChanged()
    {
        OpenListingCommand.NotifyCanExecuteChanged();
        OpenOptOutCommand.NotifyCanExecuteChanged();
        CopyOptOutTemplateCommand.NotifyCanExecuteChanged();
        CopyCcpaCommand.NotifyCanExecuteChanged();
        CopyGdprCommand.NotifyCanExecuteChanged();
    }

    public bool ConfirmExit()
    {
        if (_exitConfirmed)
            return true;

        if (IsBusy)
        {
            var busy = MessageBox.Show(
                "A scan is running. Cancel it and close? RAM will be wiped. Nothing has been written to disk.",
                AppInfo.ProductName,
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (busy != MessageBoxResult.Yes)
                return false;
            _cts?.Cancel();
        }

        if (Session.HasSubjectData)
        {
            var result = MessageBox.Show(
                "This session holds identifiers and findings in RAM. Close and wipe now? Nothing has been written to disk by this app.",
                AppInfo.ProductName,
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes)
                return false;
        }

        _exitConfirmed = true;
        return true;
    }

    public void DisposeSession()
    {
        try
        {
            Session.Dispose();
        }
        catch
        {
            // wipe is best-effort on shutdown
        }
    }

    partial void OnSelectedNavChanged(NavItemViewModel? value)
    {
        if (value is null)
            return;

        foreach (var item in NavItems)
            item.IsSelected = item == value;

        CurrentModule = value.Module switch
        {
            AppModule.Welcome => Welcome,
            AppModule.Subject => Subject,
            AppModule.Scan => Scan,
            AppModule.Fingerprint => Fingerprint,
            AppModule.Findings => Findings,
            AppModule.Removal => Removal,
            AppModule.Wipe => Wipe,
            _ => Welcome
        };
    }

    partial void OnIsBusyChanged(bool value)
    {
        StartScanCommand.NotifyCanExecuteChanged();
        CancelCommand.NotifyCanExecuteChanged();
        ExportReportCommand.NotifyCanExecuteChanged();
        WipeSessionCommand.NotifyCanExecuteChanged();
    }

    partial void OnHasCompletedScanChanged(bool value) => ExportReportCommand.NotifyCanExecuteChanged();

    [RelayCommand]
    private void Navigate(string? module)
    {
        if (Enum.TryParse<AppModule>(module, true, out var parsed))
            GoTo(parsed);
    }

    [RelayCommand(CanExecute = nameof(CanExecuteStartScan))]
    private async Task StartScanAsync()
    {
        Subject.Commit();
        if (!CanExecuteStartScan())
        {
            if (!Session.Consent.CanStartScan)
            {
                MessageBox.Show(
                    "Confirm both required consent checkboxes on Your details before starting a scan.",
                    AppInfo.ProductName,
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                GoTo(AppModule.Subject);
                return;
            }

            if (!Session.Subject.HasMinimumIdentity)
            {
                MessageBox.Show(
                    "Add a name, email, phone, or username before starting a scan.",
                    AppInfo.ProductName,
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                GoTo(AppModule.Subject);
                return;
            }

            return;
        }

        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        IsBusy = true;
        IsProgressIndeterminate = true;
        ProgressValue = 0;
        StatusText = "Scanning public listings…";
        SummaryText = "";
        Scan.ResetForRun(Session);
        GoTo(AppModule.Scan);

        var progress = new Progress<ScanProgress>(p => UiThread.Post(() => ApplyProgress(p)));

        try
        {
            var result = await _orchestrator.RunAsync(Session, progress, _cts.Token).ConfigureAwait(true);
            ApplyEngineResult(result);
            var cancelled = _cts.IsCancellationRequested;
            Scan.MarkFinished(cancelled);
            HasCompletedScan = Session.Result.Phase is ScanPhase.Completed or ScanPhase.Failed;
            RefreshResults();
            StatusText = Session.Result.Phase == ScanPhase.Failed
                ? (Session.Result.Error ?? "Scan finished with errors")
                : cancelled
                    ? "Scan cancelled"
                    : "Scan finished";
            if (Session.Result.Phase is ScanPhase.Completed or ScanPhase.Failed)
                GoTo(AppModule.Fingerprint);
        }
        catch (OperationCanceledException)
        {
            Session.Result.Phase = ScanPhase.Cancelling;
            Scan.MarkFinished(cancelled: true);
            RefreshResults();
            StatusText = "Scan cancelled";
        }
        catch (Exception ex)
        {
            Session.Result.Phase = ScanPhase.Failed;
            Session.Result.Error = PrivacySanitizer.ExceptionMessage(ex);
            Scan.MarkFinished(cancelled: false);
            RefreshResults();
            StatusText = Session.Result.Error;
            MessageBox.Show(
                Session.Result.Error,
                AppInfo.ProductName,
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        finally
        {
            IsBusy = false;
            IsProgressIndeterminate = false;
            _cts?.Dispose();
            _cts = null;
            RefreshStatus();
        }
    }

    [RelayCommand(CanExecute = nameof(CanCancel))]
    private void Cancel()
    {
        _cts?.Cancel();
        Session.Result.Phase = ScanPhase.Cancelling;
        StatusText = "Cancelling…";
        IsProgressIndeterminate = true;
    }

    private bool CanCancel() => IsBusy;

    [RelayCommand(CanExecute = nameof(CanExecuteExport))]
    private async Task ExportReportAsync()
    {
        if (!CanExecuteExport())
            return;

        var warn = MessageBox.Show(
            "The report includes the name, emails, phones, usernames, and listing URLs from this session. " +
            "Choose where to save it. This app will not keep a copy.",
            AppInfo.ProductName,
            MessageBoxButton.OKCancel,
            MessageBoxImage.Warning);
        if (warn != MessageBoxResult.OK)
            return;

        var dialog = new SaveFileDialog
        {
            Title = "Export fingerprint report",
            Filter = "Markdown (*.md)|*.md|All files (*.*)|*.*",
            DefaultExt = ".md",
            FileName = "DataBrokerFingerprint-report.md",
            AddExtension = true,
            OverwritePrompt = true
        };

        if (dialog.ShowDialog() != true || string.IsNullOrWhiteSpace(dialog.FileName))
            return;

        try
        {
            var markdown = ReportRenderer.ToMarkdown(Session);
            await ReportRenderer.WriteUserChosenFileAsync(dialog.FileName, markdown, CancellationToken.None)
                .ConfigureAwait(true);
            StatusText = "Report saved to the path you chose. This app did not keep a copy.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                PrivacySanitizer.ExceptionMessage(ex),
                AppInfo.ProductName,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void WipeSession()
    {
        if (IsBusy)
        {
            var busy = MessageBox.Show(
                "A scan is running. Cancel it and wipe this session?",
                AppInfo.ProductName,
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (busy != MessageBoxResult.Yes)
                return;
            _cts?.Cancel();
        }

        if (Session.HasSubjectData)
        {
            var confirm = MessageBox.Show(
                "Wipe all identifiers, findings, and checklist items from RAM now? This cannot be undone, and nothing was written to disk by this app.",
                AppInfo.ProductName,
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes)
                return;
        }

        RecreateSession();
    }

    [RelayCommand(CanExecute = nameof(CanExecuteOpenListing))]
    private void OpenListing()
    {
        if (!BrowserLaunch.TryOpen(CurrentFinding?.ListingUri))
        {
            MessageBox.Show(
                "No http(s) listing URL is available for the selected row.",
                AppInfo.ProductName,
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteOpenOptOut))]
    private void OpenOptOut()
    {
        var uri = CurrentFinding?.OptOutUri ?? CurrentChecklist?.OptOutUri;
        if (uri is null)
        {
            MessageBox.Show(
                "No opt-out URL is available for the selected row.",
                AppInfo.ProductName,
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        if (uri.Scheme == "mailto")
        {
            BrowserLaunch.TryOpenOrCopyMailto(uri);
            StatusText = "Opt-out is an email address — copied to the clipboard.";
            return;
        }

        if (!BrowserLaunch.TryOpen(uri))
        {
            MessageBox.Show(
                "The opt-out link is not an http(s) address, so it was not opened.",
                AppInfo.ProductName,
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteCopyTemplate))]
    private void CopyOptOutTemplate() => CopyRemovalEmail(force: null);

    [RelayCommand(CanExecute = nameof(CanExecuteCopyTemplate))]
    private void CopyCcpa() => CopyRemovalEmail(force: true);

    [RelayCommand(CanExecute = nameof(CanExecuteCopyTemplate))]
    private void CopyGdpr() => CopyRemovalEmail(force: false);

    [RelayCommand]
    private void Exit() => Application.Current.MainWindow?.Close();

    private void CopyRemovalEmail(bool? force)
    {
        var finding = CurrentFinding ?? CurrentChecklist?.Finding;
        var broker = finding?.SourceName ?? CurrentChecklist?.SourceName;
        if (string.IsNullOrWhiteSpace(broker))
            return;

        Subject.Commit();
        var ccpa = force is true;
        var gdpr = force is false;
        var body = ccpa
            ? RemovalRequestTemplates.CcpaBody(Session.Subject, broker)
            : gdpr
                ? RemovalRequestTemplates.GdprBody(Session.Subject, broker)
                : RemovalRequestTemplates.Body(Session.Subject, broker);
        var subject = ccpa
            ? RemovalRequestTemplates.CcpaSubject(Session.Subject)
            : gdpr
                ? $"Erasure request — {Session.Subject.FullName}"
                : RemovalRequestTemplates.SubjectLine(Session.Subject);
        Clipboard.SetText($"{subject}{Environment.NewLine}{Environment.NewLine}{body}");
        StatusText = ccpa
            ? "CCPA deletion email copied to the clipboard."
            : gdpr
                ? "GDPR erasure email copied to the clipboard."
                : "Deletion email copied to the clipboard.";
    }

    private void ApplyProgress(ScanProgress progress)
    {
        IsProgressIndeterminate = progress.TotalUnits <= 0;
        ProgressValue = progress.Percent;
        StatusText = PrivacySanitizer.Strip(progress.Message);
        SummaryText = string.IsNullOrWhiteSpace(progress.ModuleDisplayName)
            ? $"{progress.CompletedUnits}/{progress.TotalUnits}"
            : $"{progress.ModuleDisplayName} · {progress.CompletedUnits}/{progress.TotalUnits}";
        Scan.ApplyProgress(progress);
    }

    private void ApplyEngineResult(ScanResult result)
    {
        if (Session.IsWiped)
            return;

        if (Session.Result.Findings.Count == 0 && result.Findings.Count > 0)
            Session.ReplaceFindings(result.Findings, result.Summary.SourcesChecked, result.Summary.SourcesBlocked);

        Session.Result.Duration = result.Duration;
        if (!string.IsNullOrWhiteSpace(result.Error))
            Session.Result.Error = PrivacySanitizer.Strip(result.Error);

        if (Session.Result.Phase is ScanPhase.Idle or ScanPhase.Running or ScanPhase.Cancelling)
        {
            Session.Result.Phase = result.Phase is ScanPhase.Idle or ScanPhase.Running
                ? ScanPhase.Completed
                : result.Phase;
        }

        if (Session.Result.Summary.TotalFindings == 0 && result.Summary.TotalFindings > 0)
            Session.Result.Summary = result.Summary;

        if (Session.Result.Phase == ScanPhase.Completed && Session.RemovalChecklist.Count == 0 && result.Findings.Count > 0)
            Session.ReplaceFindings(result.Findings, result.Summary.SourcesChecked, result.Summary.SourcesBlocked);
    }

    private void RefreshResults()
    {
        HasCompletedScan = !Session.IsWiped
            && Session.Result.Phase is ScanPhase.Completed or ScanPhase.Failed;
        Fingerprint.Refresh(Session);
        Findings.Load(Session);
        Removal.Load(Session);
        OnFindingSelectionChanged();
        RefreshStatus();
    }

    private void RecreateSession()
    {
        Session.Dispose();
        Session = new EphemeralSession();
        Subject.Attach(Session);
        Scan.Clear();
        Scan.RefreshGate(Session);
        Fingerprint.Clear();
        Findings.Clear();
        Removal.Clear();
        HasCompletedScan = false;
        ProgressValue = 0;
        IsProgressIndeterminate = false;
        SummaryText = "";
        StatusText = "Session wiped. Nothing remains in this app.";
        StartScanCommand.NotifyCanExecuteChanged();
        ExportReportCommand.NotifyCanExecuteChanged();
        OnFindingSelectionChanged();
        GoTo(AppModule.Welcome);
    }

    private void RefreshStatus()
    {
        if (IsBusy)
            return;

        if (Session.IsWiped)
        {
            StatusText = "Session wiped";
            SummaryText = "";
            return;
        }

        var summary = Session.Result.Summary;
        if (Session.Result.Phase is ScanPhase.Completed or ScanPhase.Failed)
        {
            SummaryText = $"{summary.Confirmed} confirmed · {summary.Likely} likely · {summary.Possible} possible · {summary.SourcesChecked} sources";
            if (!IsBusy)
            {
                StatusText = Session.Result.Phase == ScanPhase.Failed
                    ? (Session.Result.Error ?? "Scan finished with errors")
                    : "Ready";
            }
            return;
        }

        SummaryText = "";
        if (!Session.Consent.CanStartScan)
            StatusText = "Consent required before a scan";
        else if (!Session.Subject.HasMinimumIdentity)
            StatusText = "Add a name, email, phone, or username to scan";
        else
            StatusText = "Ready";
    }
}
