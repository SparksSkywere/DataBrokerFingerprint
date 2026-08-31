using DataBrokerFingerprint.Core.Models;
using DataBrokerFingerprint.Core.Privacy;

namespace DataBrokerFingerprint.Tests;

public sealed class SanitizerTests
{
    [Fact]
    public void Strip_RedactsEmailsPhonesAndQueryNameEmailQ()
    {
        var stripped = PrivacySanitizer.Strip(
            "Contact jane.doe@example.test at +1 (512) 555-0199 via /results?name=Jane+Doe&email=jane.doe@example.test&q=secret");

        Assert.DoesNotContain("jane.doe@example.test", stripped, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[email]", stripped);
        Assert.DoesNotContain("555-0199", stripped);
        Assert.Contains("[phone]", stripped);
        Assert.DoesNotContain("Jane+Doe", stripped, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret", stripped, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[redacted]", stripped, StringComparison.OrdinalIgnoreCase);

        var nameQuery = PrivacySanitizer.Strip("https://example.test/find?name=Jane+Doe");
        Assert.Contains("name=", nameQuery, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[redacted]", nameQuery, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Jane+Doe", nameQuery, StringComparison.OrdinalIgnoreCase);

        var emailQuery = PrivacySanitizer.Strip("https://example.test/find?email=someone@example.test");
        Assert.Contains("email=", emailQuery, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("someone@example.test", emailQuery, StringComparison.OrdinalIgnoreCase);

        var qQuery = PrivacySanitizer.Strip("https://example.test/find?q=secret");
        Assert.Contains("q=", qQuery, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[redacted]", qQuery, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret", qQuery, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ExceptionMessage_DoesNotKeepAnEmail()
    {
        var ex = new InvalidOperationException("Lookup failed for jane.doe@example.test");
        var message = PrivacySanitizer.ExceptionMessage(ex);

        Assert.DoesNotContain("jane.doe@example.test", message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("[email]", message);
    }

    [Fact]
    public void ContainsSubject_DetectsFullNameInBlob()
    {
        var subject = new SubjectProfile
        {
            FirstName = "Jane",
            LastName = "Doe"
        };

        Assert.True(PrivacySanitizer.ContainsSubject("Public listing for Jane Doe in Travis County.", subject));
        Assert.False(PrivacySanitizer.ContainsSubject("No identifying material here.", subject));
    }
}
