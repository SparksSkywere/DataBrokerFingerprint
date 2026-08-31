using DataBrokerFingerprint.Core.Models;

namespace DataBrokerFingerprint.Core.Reporting;

public static class RemovalRequestTemplates
{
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
            $"  Name: {subject.FullName}\r\n" +
            Line("City / State", Join(subject.City, subject.State)) +
            Emails(subject) +
            Phones(subject) +
            "\r\nPlease confirm deletion in writing and identify any exception you rely on.\r\n\r\n" +
            "This message is sent by me, the data subject.\r\n";
    }

    public static string GdprBody(SubjectProfile subject, string brokerName)
    {
        return
            $"To the data protection officer at {brokerName},\r\n\r\n" +
            "I am exercising my right to erasure under Article 17 GDPR. Please erase all personal data you process about me " +
            "and instruct processors and recipients to do the same.\r\n\r\n" +
            $"  Name: {subject.FullName}\r\n" +
            Line("City / State", Join(subject.City, subject.State)) +
            Emails(subject) +
            Phones(subject) +
            "\r\nPlease confirm erasure and provide the identity of any third parties to whom the data was disclosed.\r\n";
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
