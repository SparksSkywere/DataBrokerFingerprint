using CommunityToolkit.Mvvm.ComponentModel;

namespace DataBrokerFingerprint.ViewModels;

public enum AppModule
{
    Welcome,
    Subject,
    Scan,
    Fingerprint,
    Findings,
    Removal,
    Wipe
}

public sealed partial class NavItemViewModel : ObservableObject
{
    public NavItemViewModel(AppModule module, string title, string glyph)
    {
        Module = module;
        Title = title;
        Glyph = glyph;
    }

    public AppModule Module { get; }
    public string Title { get; }
    public string Glyph { get; }

    [ObservableProperty] private bool _isSelected;
}
