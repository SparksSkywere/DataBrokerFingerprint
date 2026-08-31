using System.Windows;
using System.Windows.Threading;
using DataBrokerFingerprint.Core.Catalog;
using DataBrokerFingerprint.Core.Privacy;
using DataBrokerFingerprint.Engine;
using DataBrokerFingerprint.ViewModels;
using DataBrokerFingerprint.Core;

namespace DataBrokerFingerprint;

public partial class App : Application
{
    private MainViewModel? _main;

    protected override void OnStartup(StartupEventArgs e)
    {
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        base.OnStartup(e);

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        try
        {
            var session = new EphemeralSession();
            var catalog = BrokerCatalog.LoadEmbedded();
            var orchestrator = new ScanOrchestrator(catalog);
            _main = new MainViewModel(session, orchestrator);
            var window = new MainWindow(_main);
            MainWindow = window;
            window.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                PrivacySanitizer.ExceptionMessage(ex),
                AppInfo.ProductName,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _main?.DisposeSession();
        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs args)
    {
        MessageBox.Show(
            PrivacySanitizer.ExceptionMessage(args.Exception),
            AppInfo.ProductName,
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        args.Handled = true;
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs args)
    {
        if (args.ExceptionObject is not Exception ex)
            return;

        var message = PrivacySanitizer.ExceptionMessage(ex);
        if (Dispatcher.CheckAccess())
        {
            MessageBox.Show(message, AppInfo.ProductName, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        Dispatcher.Invoke(() =>
            MessageBox.Show(message, AppInfo.ProductName, MessageBoxButton.OK, MessageBoxImage.Error));
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs args)
    {
        var message = PrivacySanitizer.ExceptionMessage(args.Exception);
        Dispatcher.Invoke(() =>
            MessageBox.Show(message, AppInfo.ProductName, MessageBoxButton.OK, MessageBoxImage.Error));
        args.SetObserved();
    }
}
