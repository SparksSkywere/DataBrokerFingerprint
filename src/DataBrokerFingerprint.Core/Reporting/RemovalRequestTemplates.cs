using DataBrokerFingerprint.Core.Matching;
using DataBrokerFingerprint.Core.Models;

namespace DataBrokerFingerprint.Core.Reporting;

public static class RemovalRequestTemplates
{
    public static string SubjectLine(SubjectProfile subject) =>
        Geography.Framework(subject.Country) switch
        {
            PrivacyFramework.Gdpr => $"Erasure request — {subject.FullName}",
            PrivacyFramework.Ccpa => CcpaSubject(subject),
            PrivacyFramework.Pipeda => $"PIPEDA access and deletion request — {subject.FullName}",
            PrivacyFramework.Lgpd => $"LGPD deletion request — {subject.FullName}",
            PrivacyFramework.Popia => $"POPIA deletion request — {subject.FullName}",
            PrivacyFramework.PrivacyAct => $"Privacy Act deletion request — {subject.FullName}",
            _ => $"Personal data deletion request — {subject.FullName}"
        };

    public static string Body(SubjectProfile subject, string brokerName) =>
        Geography.Framework(subject.Country) switch
        {
            PrivacyFramework.Gdpr => GdprBody(subject, brokerName),
            PrivacyFramework.Ccpa => CcpaBody(subject, brokerName),
            _ => GenericBody(subject, brokerName)
        };

    public static string CcpaSubject(SubjectProfile subject) =>
        $"California consumer deletion request — {subject.FullName}";

    public static string CcpaBody(SubjectProfile subject, string brokerName)
    {
        return
            $"To the privacy / data-deletion team at {brokerName},\r\n\r\n" +
            "I am a consumer exercising my right to delete personal information under the California Consumer Privacy Act (CCPA/CPRA) " +
            "and any similar state privacy law that applies.\r\n\r\n" +
            "Please delete all personal information you maintain about me, including any profiles, derived data, and records sold or shared with affiliates or downstream brokers.\r\n\r\n" +
            "Identifying details (for matching only):\r\n" +
            IdentityBlock(subject) +
            "\r\nPlease confirm deletion in writing and identify any exception you rely on.\r\n\r\n" +
            "This message is sent by me, the data subject.\r\n";
    }

    public static string GdprBody(SubjectProfile subject, string brokerName)
    {
        return
            $"To the data protection officer at {brokerName},\r\n\r\n" +
            "I am exercising my right to erasure under Article 17 GDPR (and the UK GDPR where it applies). Please erase all personal data you process about me " +
            "and instruct processors and recipients to do the same.\r\n\r\n" +
            IdentityBlock(subject) +
            "\r\nPlease confirm erasure and provide the identity of any third parties to whom the data was disclosed.\r\n";
    }

    public static string GenericBody(SubjectProfile subject, string brokerName)
    {
        var country = Geography.CountryName(subject.Country);
        var law = Geography.Framework(subject.Country) switch
        {
            PrivacyFramework.Pipeda => "PIPEDA and applicable Canadian privacy law",
            PrivacyFramework.PrivacyAct => "the Privacy Act and applicable local privacy law",
            PrivacyFramework.Lgpd => "the Brazilian LGPD",
            PrivacyFramework.Popia => "the South African POPIA",
            _ => string.IsNullOrWhiteSpace(country)
                ? "applicable privacy and data-protection law"
                : $"applicable privacy and data-protection law in {country}"
        };

        return
            $"To the privacy / data-deletion team at {brokerName},\r\n\r\n" +
            $"I am the data subject named below. Please delete all personal information you maintain about me under {law}, " +
            "including profiles, derived data, and records shared with affiliates or downstream brokers.\r\n\r\n" +
            IdentityBlock(subject) +
            "\r\nPlease confirm deletion in writing and identify any exception you rely on.\r\n";
    }

    private static string IdentityBlock(SubjectProfile subject) =>
        $"  Name: {subject.FullName}\r\n" +
        Line("Location", Location(subject)) +
        Emails(subject) +
        Phones(subject);

    private static string Location(SubjectProfile subject)
    {
        var country = Geography.CountryName(subject.Country);
        return Join(subject.City, subject.State, country);
    }

    private static string Emails(SubjectProfile subject) =>
        subject.HasEmail ? $"  Email: {string.Join(", ", subject.NormalizedEmails())}\r\n" : "";

    private static string Phones(SubjectProfile subject) =>
        subject.HasPhone ? $"  Phone: {string.Join(", ", subject.Phones.Where(static p => p.Length > 0))}\r\n" : "";

    private static string Line(string label, string value) =>
        string.IsNullOrWhiteSpace(value) ? "" : $"  {label}: {value}\r\n";

    private static string Join(params string[] parts) =>
        string.Join(", ", parts.Where(static p => !string.IsNullOrWhiteSpace(p)));
}
