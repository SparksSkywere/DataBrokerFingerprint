using DataBrokerFingerprint.Core.Models;
using DataBrokerFingerprint.Core.Privacy;

namespace DataBrokerFingerprint.Tests;

public sealed class SessionWipeTests
{
    [Fact]
    public void Wipe_ClearsSubjectFindingsAndConsent_AndBlocksReplaceFindings()
    {
        using var session = new EphemeralSession();
        session.Subject.FirstName = "Jane";
        session.Subject.LastName = "Doe";
        session.Subject.Emails.Add("jane.doe@example.test");
        session.Subject.Phones.Add("+1 (512) 555-0199");
        session.Subject.Usernames.Add("jane-doe");
        session.Consent.IsSelfOrAuthorized = true;
        session.Consent.UnderstandsThirdPartiesReceiveIdentifiers = true;
        session.Consent.AllowsBreachLookup = true;

        session.ReplaceFindings(
            [
                new Finding
                {
                    Id = "finding-1",
                    SourceId = "truepeoplesearch",
                    SourceName = "TruePeopleSearch",
                    Category = FindingCategory.PeopleSearch,
                    Confidence = FindingConfidence.Confirmed,
                    Title = "Sample listing"
                }
            ],
            sourcesChecked: 1,
            sourcesBlocked: 0);

        Assert.True(session.Subject.HasMinimumIdentity);
        Assert.NotEmpty(session.Result.Findings);

        session.Wipe();

        Assert.False(session.Subject.HasMinimumIdentity);
        Assert.Empty(session.Result.Findings);
        Assert.True(session.IsWiped);
        Assert.False(session.Consent.IsSelfOrAuthorized);
        Assert.False(session.Consent.UnderstandsThirdPartiesReceiveIdentifiers);
        Assert.False(session.Consent.AllowsBreachLookup);
        Assert.False(session.Consent.CanStartScan);

        Assert.Throws<InvalidOperationException>(() =>
            session.ReplaceFindings(
                [
                    new Finding
                    {
                        Id = "finding-2",
                        SourceId = "truepeoplesearch",
                        SourceName = "TruePeopleSearch",
                        Category = FindingCategory.PeopleSearch,
                        Confidence = FindingConfidence.Possible,
                        Title = "Must not land after wipe"
                    }
                ],
                sourcesChecked: 1,
                sourcesBlocked: 0));
    }

    [Fact]
    public void ResetForNewSearch_ClearsSubjectWithoutWipingLiveSession()
    {
        using var session = new EphemeralSession();
        session.Subject.FirstName = "Jane";
        session.Subject.LastName = "Doe";
        session.Subject.Emails.Add("jane.doe@example.test");
        session.Subject.Phones.Add("5125550199");
        session.Subject.Usernames.Add("jane-doe");
        session.Consent.IsSelfOrAuthorized = true;
        session.Consent.UnderstandsThirdPartiesReceiveIdentifiers = true;

        session.ReplaceFindings(
            [
                new Finding
                {
                    Id = "finding-reset",
                    SourceId = "fastpeoplesearch",
                    SourceName = "FastPeopleSearch",
                    Category = FindingCategory.PeopleSearch,
                    Confidence = FindingConfidence.Likely,
                    Title = "Prior search"
                }
            ],
            sourcesChecked: 1,
            sourcesBlocked: 0);

        session.ResetForNewSearch();

        Assert.False(session.IsWiped);
        Assert.False(session.Subject.HasMinimumIdentity);
        Assert.Empty(session.Subject.Emails);
        Assert.Empty(session.Subject.Phones);
        Assert.Empty(session.Subject.Usernames);
        Assert.Empty(session.Result.Findings);

        session.ReplaceFindings(
            [
                new Finding
                {
                    Id = "finding-after-reset",
                    SourceId = "fastpeoplesearch",
                    SourceName = "FastPeopleSearch",
                    Category = FindingCategory.PeopleSearch,
                    Confidence = FindingConfidence.Possible,
                    Title = "New search"
                }
            ],
            sourcesChecked: 1,
            sourcesBlocked: 0);

        Assert.False(session.IsWiped);
        Assert.Single(session.Result.Findings);
    }
}
