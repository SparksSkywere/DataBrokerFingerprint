using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DataBrokerFingerprint.ViewModels;

public sealed partial class WipeViewModel : ObservableObject
{
    public WipeViewModel(MainViewModel shell)
    {
        Shell = shell;
    }

    public MainViewModel Shell { get; }

    public string HonestLimitations { get; } =
        ".NET strings are immutable. Wipe clears the in-memory collections, drops the session, and asks the garbage collector to run. " +
        "That is a best-effort RAM clear for this process — not a forensic guarantee that identifiers cannot be recovered from memory, swap, or crash dumps taken by the operating system.";

    [RelayCommand]
    private void WipeNow() => Shell.WipeSessionCommand.Execute(null);
}
