using DataBrokerFingerprint.Core.Catalog;
using DataBrokerFingerprint.Core.Matching;
using DataBrokerFingerprint.Core.Models;

namespace DataBrokerFingerprint.Tests;

public sealed class CatalogTests
{
    [Fact]
    public void LoadEmbedded_ReturnsManyBrokersAndUsernameSites()
    {
        var catalog = BrokerCatalog.LoadEmbedded();

        Assert.True(catalog.Brokers.Count >= 40, $"Expected at least 40 brokers, got {catalog.Brokers.Count}.");
        Assert.True(catalog.UsernameSites.Count >= 40, $"Expected at least 40 username sites, got {catalog.UsernameSites.Count}.");
    }

    [Fact]
    public void EveryBroker_HasNonEmptyIdAndName()
    {
        var catalog = BrokerCatalog.LoadEmbedded();

        foreach (var broker in catalog.Brokers)
        {
            Assert.False(string.IsNullOrWhiteSpace(broker.Id), "Broker Id must be non-empty.");
            Assert.False(string.IsNullOrWhiteSpace(broker.Name), $"Broker '{broker.Id}' Name must be non-empty.");
        }
    }

    [Fact]
    public void EveryUsernameSite_ProfileUrlTemplateContainsUsernameToken()
    {
        var catalog = BrokerCatalog.LoadEmbedded();

        foreach (var site in catalog.UsernameSites)
        {
            Assert.False(string.IsNullOrWhiteSpace(site.Id), "Username site Id must be non-empty.");
            Assert.False(string.IsNullOrWhiteSpace(site.ProfileUrlTemplate), $"Site '{site.Id}' template must be non-empty.");
            Assert.Contains("{username}", site.ProfileUrlTemplate, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void BrokerAndUsernameSiteIds_AreUniqueWithinEachCatalog()
    {
        var catalog = BrokerCatalog.LoadEmbedded();

        var brokerIds = catalog.Brokers.Select(static b => b.Id).ToList();
        Assert.Equal(brokerIds.Count, brokerIds.Distinct(StringComparer.OrdinalIgnoreCase).Count());

        var siteIds = catalog.UsernameSites.Select(static s => s.Id).ToList();
        Assert.Equal(siteIds.Count, siteIds.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void QueryBuilder_ExpandsTruePeopleSearchAndFastPeopleSearchToAbsoluteUris()
    {
        var catalog = BrokerCatalog.LoadEmbedded();
        var subject = new SubjectProfile
        {
            FirstName = "Jane",
            LastName = "Doe",
            City = "Austin",
            State = "TX",
            Country = "US"
        };

        var truePeople = catalog.Brokers.Single(static b => b.Id == "truepeoplesearch");
        var fastPeople = catalog.Brokers.Single(static b => b.Id == "fastpeoplesearch");

        AssertAbsoluteHttpUri(QueryBuilder.Expand(truePeople.SearchUrlTemplate, subject));
        AssertAbsoluteHttpUri(QueryBuilder.Expand(fastPeople.SearchUrlTemplate, subject));
        AssertAbsoluteHttpUri(QueryBuilder.ExpandEncoded(truePeople.SearchUrlTemplate, subject));
        AssertAbsoluteHttpUri(QueryBuilder.ExpandEncoded(fastPeople.SearchUrlTemplate, subject));
    }

    [Fact]
    public void PhoneNormalizer_Digits_StripsPlusOneAndPunctuation()
    {
        Assert.Equal("5125550199", PhoneNormalizer.Digits("+1 (512) 555-0199"));
        Assert.Equal("5125550199", PhoneNormalizer.Digits("1-512-555-0199"));
        Assert.Equal("5125550199", PhoneNormalizer.Digits("(512) 555.0199"));
    }

    [Fact]
    public void UsStates_Abbreviation_TexasIsTx()
    {
        Assert.Equal("TX", UsStates.Abbreviation("Texas"));
    }

    [Fact]
    public void Geography_ListsWorldwideCountriesAndUkRegions()
    {
        Assert.True(Geography.Countries.Count >= 200, $"Expected 200+ countries, got {Geography.Countries.Count}.");
        Assert.Equal("GB", Geography.NormalizeCountry("United Kingdom"));
        Assert.Equal("GB", Geography.NormalizeCountry("UK"));
        Assert.Contains(Geography.Regions("GB"), static r => r.Code == "ENG");
        Assert.Equal(PrivacyFramework.Gdpr, Geography.Framework("GB"));
        Assert.Equal(PrivacyFramework.Ccpa, Geography.Framework("US"));
        Assert.False(Geography.IsNanp("GB"));
        Assert.True(Geography.IsNanp("US"));
    }

    [Fact]
    public void PeopleSearchBrokers_AreScopedByCountry()
    {
        var catalog = BrokerCatalog.LoadEmbedded();
        var truePeople = catalog.Brokers.Single(static b => b.Id == "truepeoplesearch");
        var uk192 = catalog.Brokers.Single(static b => b.Id == "192com");
        var infobel = catalog.Brokers.Single(static b => b.Id == "infobel");

        Assert.True(truePeople.AppliesTo("US"));
        Assert.False(truePeople.AppliesTo("GB"));
        Assert.True(uk192.AppliesTo("GB"));
        Assert.False(uk192.AppliesTo("US"));
        Assert.True(infobel.AppliesTo("US"));
        Assert.True(infobel.AppliesTo("JP"));
    }

    [Fact]
    public void EveryUsernameSite_HasItsOwnOptOutUrl()
    {
        var catalog = BrokerCatalog.LoadEmbedded();
        var urls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var site in catalog.UsernameSites)
        {
            Assert.False(string.IsNullOrWhiteSpace(site.OptOutUrl), $"Site '{site.Id}' is missing optOutUrl.");
            Assert.True(
                Uri.TryCreate(site.OptOutUrl, UriKind.Absolute, out var uri)
                && uri.Scheme is "http" or "https" or "mailto",
                $"Site '{site.Id}' opt-out is not an absolute http(s)/mailto URI: '{site.OptOutUrl}'.");
            Assert.True(urls.Add(site.OptOutUrl), $"Site '{site.Id}' reuses opt-out URL '{site.OptOutUrl}'.");
        }
    }

    [Fact]
    public void PhoneNormalizer_Digits_KeepsUkCountryCode()
    {
        Assert.Equal("447911123456", PhoneNormalizer.Digits("+44 7911 123456", "GB"));
        Assert.Equal("5125550199", PhoneNormalizer.Digits("+1 (512) 555-0199", "US"));
    }

    private static void AssertAbsoluteHttpUri(string value)
    {
        Assert.False(string.IsNullOrWhiteSpace(value), "Expanded template was empty.");
        Assert.True(Uri.TryCreate(value, UriKind.Absolute, out var uri), $"Not an absolute URI: '{value}'.");
        Assert.True(uri.Scheme is "http" or "https", $"Expected http(s), got '{uri.Scheme}' for '{value}'.");
    }
}
