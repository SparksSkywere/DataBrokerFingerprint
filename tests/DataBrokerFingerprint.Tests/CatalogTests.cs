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
            State = "TX"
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

    private static void AssertAbsoluteHttpUri(string value)
    {
        Assert.False(string.IsNullOrWhiteSpace(value), "Expanded template was empty.");
        Assert.True(Uri.TryCreate(value, UriKind.Absolute, out var uri), $"Not an absolute URI: '{value}'.");
        Assert.True(uri.Scheme is "http" or "https", $"Expected http(s), got '{uri.Scheme}' for '{value}'.");
    }
}
