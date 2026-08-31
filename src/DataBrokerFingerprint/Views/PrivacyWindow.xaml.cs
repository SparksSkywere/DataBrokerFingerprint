using System.Windows;
using DataBrokerFingerprint.Core;
using DataBrokerFingerprint.Helpers;

namespace DataBrokerFingerprint.Views;

public partial class PrivacyWindow : Window
{
    public PrivacyWindow()
    {
        InitializeComponent();
        AppIcon.ApplyTo(this);
        Title = "How this protects you";
        PledgeText.Text = AppInfo.PrivacyPledge;
    }

    private void Ok_Click(object sender, RoutedEventArgs e) => Close();
}
