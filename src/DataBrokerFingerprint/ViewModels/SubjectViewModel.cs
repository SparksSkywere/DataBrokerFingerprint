using CommunityToolkit.Mvvm.ComponentModel;
using DataBrokerFingerprint.Core.Matching;
using DataBrokerFingerprint.Core.Privacy;

namespace DataBrokerFingerprint.ViewModels;

public sealed partial class SubjectViewModel : ObservableObject
{
    private EphemeralSession _session;
    private bool _suppress;

    public SubjectViewModel(MainViewModel shell, EphemeralSession session)
    {
        Shell = shell;
        _session = session;
        Countries = Geography.Countries
            .Select(static c => new CountryOption(c.Code, $"{c.Name} ({c.Code})"))
            .ToArray();
        Attach(session);
    }

    public MainViewModel Shell { get; }

    public IReadOnlyList<CountryOption> Countries { get; }

    [ObservableProperty] private IReadOnlyList<StateOption> _regions = [];

    [ObservableProperty] private string _firstName = "";
    [ObservableProperty] private string _middleName = "";
    [ObservableProperty] private string _lastName = "";
    [ObservableProperty] private string _suffix = "";
    [ObservableProperty] private string _maidenName = "";
    [ObservableProperty] private string _aliasesText = "";
    [ObservableProperty] private string _city = "";
    [ObservableProperty] private string _state = "";
    [ObservableProperty] private string _postalCode = "";
    [ObservableProperty] private string _country = Geography.DefaultCountryCode();
    [ObservableProperty] private string _birthYearText = "";
    [ObservableProperty] private string _emailsText = "";
    [ObservableProperty] private string _phonesText = "";
    [ObservableProperty] private string _usernamesText = "";
    [ObservableProperty] private bool _isSelfOrAuthorized;
    [ObservableProperty] private bool _understandsThirdParties;
    [ObservableProperty] private bool _allowBreachLookup;
    [ObservableProperty] private bool _searchPeopleSearch = true;
    [ObservableProperty] private bool _searchDataBrokers = true;
    [ObservableProperty] private bool _searchUsernames = true;
    [ObservableProperty] private bool _searchEmailPresence = true;
    [ObservableProperty] private bool _searchWeb = true;
    [ObservableProperty] private bool _searchPhones = true;
    [ObservableProperty] private bool _searchSocial = true;
    [ObservableProperty] private bool _searchPublicRecords = true;

    public bool HasMinimumIdentity => _session.Subject.HasMinimumIdentity;
    public bool CanStartScan => _session.Consent.CanStartScan && _session.Subject.HasMinimumIdentity;

    public void Attach(EphemeralSession session)
    {
        _session = session;
        _suppress = true;
        try
        {
            var s = session.Subject;
            FirstName = s.FirstName;
            MiddleName = s.MiddleName;
            LastName = s.LastName;
            Suffix = s.Suffix;
            MaidenName = s.MaidenName;
            AliasesText = string.Join(Environment.NewLine, s.Aliases);
            City = s.City;
            State = s.State;
            PostalCode = s.PostalCode;
            Country = string.IsNullOrWhiteSpace(s.Country) ? Geography.DefaultCountryCode() : Geography.NormalizeCountry(s.Country);
            RefreshRegions();
            BirthYearText = s.BirthYear?.ToString() ?? "";
            EmailsText = string.Join(Environment.NewLine, s.Emails);
            PhonesText = string.Join(Environment.NewLine, s.Phones);
            UsernamesText = string.Join(Environment.NewLine, s.Usernames);

            IsSelfOrAuthorized = session.Consent.IsSelfOrAuthorized;
            UnderstandsThirdParties = session.Consent.UnderstandsThirdPartiesReceiveIdentifiers;
            AllowBreachLookup = session.Consent.AllowsBreachLookup;

            SearchPeopleSearch = session.Options.SearchPeopleSearch;
            SearchDataBrokers = session.Options.SearchDataBrokers;
            SearchUsernames = session.Options.SearchUsernames;
            SearchEmailPresence = session.Options.SearchEmailPresence;
            SearchWeb = session.Options.SearchWeb;
            SearchPhones = session.Options.SearchPhones;
            SearchSocial = session.Options.SearchSocial;
            SearchPublicRecords = session.Options.SearchPublicRecords;
        }
        finally
        {
            _suppress = false;
        }

        Commit();
    }

    public void Commit()
    {
        var s = _session.Subject;
        s.FirstName = FirstName.Trim();
        s.MiddleName = MiddleName.Trim();
        s.LastName = LastName.Trim();
        s.Suffix = Suffix.Trim();
        s.MaidenName = MaidenName.Trim();
        s.City = City.Trim();
        s.Country = string.IsNullOrWhiteSpace(Country) ? Geography.DefaultCountryCode() : Geography.NormalizeCountry(Country);
        s.State = string.IsNullOrWhiteSpace(State) ? "" : Geography.NormalizeRegion(s.Country, State);
        s.PostalCode = PostalCode.Trim();
        s.BirthYear = ParseBirthYear(BirthYearText);

        ReplaceList(s.Aliases, SplitFlexible(AliasesText));
        ReplaceList(s.Emails, SplitLines(EmailsText));
        ReplaceList(s.Phones, SplitLines(PhonesText));
        ReplaceList(s.Usernames, SplitLines(UsernamesText).Select(static u => u.TrimStart('@')));

        _session.Consent.IsSelfOrAuthorized = IsSelfOrAuthorized;
        _session.Consent.UnderstandsThirdPartiesReceiveIdentifiers = UnderstandsThirdParties;
        _session.Consent.AllowsBreachLookup = AllowBreachLookup;

        _session.Options.SearchPeopleSearch = SearchPeopleSearch;
        _session.Options.SearchDataBrokers = SearchDataBrokers;
        _session.Options.SearchUsernames = SearchUsernames;
        _session.Options.SearchEmailPresence = SearchEmailPresence;
        _session.Options.SearchWeb = SearchWeb;
        _session.Options.SearchPhones = SearchPhones;
        _session.Options.SearchSocial = SearchSocial;
        _session.Options.SearchPublicRecords = SearchPublicRecords;
        _session.Options.SearchBreaches = AllowBreachLookup;

        OnPropertyChanged(nameof(HasMinimumIdentity));
        OnPropertyChanged(nameof(CanStartScan));
    }

    partial void OnFirstNameChanged(string value) => Push();
    partial void OnMiddleNameChanged(string value) => Push();
    partial void OnLastNameChanged(string value) => Push();
    partial void OnSuffixChanged(string value) => Push();
    partial void OnMaidenNameChanged(string value) => Push();
    partial void OnAliasesTextChanged(string value) => Push();
    partial void OnCityChanged(string value) => Push();
    partial void OnStateChanged(string value) => Push();
    partial void OnPostalCodeChanged(string value) => Push();
    partial void OnCountryChanged(string value)
    {
        if (!_suppress)
            RefreshRegions();
        Push();
    }
    partial void OnBirthYearTextChanged(string value) => Push();
    partial void OnEmailsTextChanged(string value) => Push();
    partial void OnPhonesTextChanged(string value) => Push();
    partial void OnUsernamesTextChanged(string value) => Push();
    partial void OnIsSelfOrAuthorizedChanged(bool value) => Push();
    partial void OnUnderstandsThirdPartiesChanged(bool value) => Push();
    partial void OnAllowBreachLookupChanged(bool value) => Push();
    partial void OnSearchPeopleSearchChanged(bool value) => Push();
    partial void OnSearchDataBrokersChanged(bool value) => Push();
    partial void OnSearchUsernamesChanged(bool value) => Push();
    partial void OnSearchEmailPresenceChanged(bool value) => Push();
    partial void OnSearchWebChanged(bool value) => Push();
    partial void OnSearchPhonesChanged(bool value) => Push();
    partial void OnSearchSocialChanged(bool value) => Push();
    partial void OnSearchPublicRecordsChanged(bool value) => Push();

    private void Push()
    {
        if (_suppress)
            return;
        Commit();
        Shell.OnIdentityChanged();
    }

    private void RefreshRegions()
    {
        Regions = Geography.Regions(Country)
            .Select(static r => new StateOption(r.Code, string.IsNullOrEmpty(r.Code) ? r.Name : $"{r.Code} — {r.Name}"))
            .ToArray();
    }

    private static int? ParseBirthYear(string text)
    {
        if (!int.TryParse(text.Trim(), out var year))
            return null;
        var max = DateTime.Now.Year;
        return year is >= 1900 && year <= max ? year : null;
    }

    private static IEnumerable<string> SplitLines(string text) =>
        (text ?? "").Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(static s => s.Length > 0);

    private static IEnumerable<string> SplitFlexible(string text) =>
        (text ?? "").Split(['\r', '\n', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(static s => s.Length > 0);

    private static void ReplaceList(List<string> target, IEnumerable<string> values)
    {
        target.Clear();
        target.AddRange(values);
    }
}

public sealed record StateOption(string Abbreviation, string Display);

public sealed record CountryOption(string Code, string Display);
