using DataBrokerFingerprint.Core.Matching;
using DataBrokerFingerprint.Core.Models;
using DataBrokerFingerprint.Core.Reporting;

namespace DataBrokerFingerprint.Tests;

public sealed class TemplateTests
{
    [Fact]
    public void CcpaBody_IncludesBrokerNameAndCcpa()
    {
        var subject = new SubjectProfile
        {
            FirstName = "Jane",
            LastName = "Doe",
            City = "Austin",
            State = "TX"
        };

        var body = RemovalRequestTemplates.CcpaBody(subject, "TruePeopleSearch");

        Assert.Contains("TruePeopleSearch", body, StringComparison.Ordinal);
        Assert.Contains("CCPA", body, StringComparison.Ordinal);
    }

    [Fact]
    public void QueryBuilder_Tokens_FirstLastPhoneDigitsCityHyphen()
    {
        var subject = new SubjectProfile
        {
            FirstName = "Jane",
            LastName = "Doe",
            City = "El Paso",
            State = "TX",
            Country = "US",
            Phones = { "+1 (915) 555-0142" }
        };

        var tokens = QueryContext.From(subject).Tokens;

        Assert.Equal("jane-doe", tokens["first-last"]);
        Assert.Equal("9155550142", tokens["phone-digits"]);
        Assert.Equal("el-paso", tokens["city-hyphen"]);
    }
}
