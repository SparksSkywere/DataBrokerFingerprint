using DataBrokerFingerprint.Core.Matching;
using DataBrokerFingerprint.Core.Models;

namespace DataBrokerFingerprint.Tests;

public sealed class MatcherTests
{
    [Fact]
    public void MatchedInText_FindsNameAndCity()
    {
        var subject = new SubjectProfile
        {
            FirstName = "Jane",
            LastName = "Doe",
            City = "Austin",
            State = "TX"
        };

        var hits = AttributeMatcher.MatchedInText(subject, "Jane Doe lives in Austin, TX.");

        Assert.Contains("name", hits);
        Assert.Contains("city", hits);
    }

    [Fact]
    public void FromSignals_NameAndCityFetched_IsConfirmed()
    {
        var confidence = AttributeMatcher.FromSignals(
            fetched: true,
            matched: ["name", "city"],
            negativeHit: false,
            blocked: false);

        Assert.Equal(FindingConfidence.Confirmed, confidence);
    }

    [Fact]
    public void FromSignals_Blocked_IsPossible()
    {
        var confidence = AttributeMatcher.FromSignals(
            fetched: true,
            matched: ["name", "city"],
            negativeHit: false,
            blocked: true);

        Assert.Equal(FindingConfidence.Possible, confidence);
    }
}
