using System.ComponentModel;
using System.Windows;
using DataBrokerFingerprint.Core;
using DataBrokerFingerprint.Helpers;
using DataBrokerFingerprint.ViewModels;
using DataBrokerFingerprint.Views;

namespace DataBrokerFingerprint;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        Title = AppInfo.ProductName;
        AppIcon.ApplyTo(this);
        DataContext = viewModel;
        _viewModel = viewModel;
    }

    private void Window_Closing(object sender, CancelEventArgs e)
    {
        if (!_viewModel.ConfirmExit())
            e.Cancel = true;
    }

    private void About_Click(object sender, RoutedEventArgs e)
    {
        var about = new AboutWindow { Owner = this };
        about.ShowDialog();
    }

    private void HowThisProtectsYou_Click(object sender, RoutedEventArgs e)
    {
        var privacy = new PrivacyWindow { Owner = this };
        privacy.ShowDialog();
    }
}
