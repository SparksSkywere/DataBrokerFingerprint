using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DataBrokerFingerprint.Core;

namespace DataBrokerFingerprint.ViewModels;

public sealed partial class WelcomeViewModel : ObservableObject
{
    public WelcomeViewModel(MainViewModel shell)
    {
        Shell = shell;
    }

    public MainViewModel Shell { get; }

    public string ProductName => AppInfo.ProductName;
    public string Company => AppInfo.Company;
    public string Description => AppInfo.Description;
    public string PrivacyPledge => AppInfo.PrivacyPledge;

    [RelayCommand]
    private void GetStarted() => Shell.GoTo(AppModule.Subject);
}
