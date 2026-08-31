using DataBrokerFingerprint.Core.Models;
using DataBrokerFingerprint.Core.Reporting;

namespace DataBrokerFingerprint.Core.Catalog;

public static class BrokerPlaybook
{
    public static RemovalPlaybook From(BrokerDefinition broker, SubjectProfile subject)
    {
        var steps = broker.OptOutSteps.Count > 0
            ? broker.OptOutSteps
            : DefaultSteps(broker);

        return new RemovalPlaybook
        {
            Method = broker.OptOutMethod,
            OptOutUrl = broker.OptOutUrl,
            Steps = steps,
            EmailTo = broker.OptOutMethod == OptOutMethod.Email ? broker.OptOutUrl.Replace("mailto:", "", StringComparison.OrdinalIgnoreCase) : null,
            EmailSubject = broker.OptOutMethod == OptOutMethod.Email ? RemovalRequestTemplates.CcpaSubject(subject) : null,
            EmailBody = broker.OptOutMethod == OptOutMethod.Email ? RemovalRequestTemplates.CcpaBody(subject, broker.Name) : null,
            TypicalSla = broker.TypicalSla,
            RequiresListingUrl = broker.RequiresListingUrl,
            RequiresIdVerification = broker.RequiresIdVerification
        };
    }

    private static IReadOnlyList<string> DefaultSteps(BrokerDefinition broker)
    {
        if (string.IsNullOrWhiteSpace(broker.OptOutUrl))
        {
            return
            [
                $"Open {broker.Name} and search for your listing.",
                "Use the site's privacy, suppression, or 'do not sell' link (usually in the footer).",
                "Submit a deletion request and confirm any email they send.",
                "Recheck in 7–14 days; people-search sites often repopulate from other brokers."
            ];
        }

        return
        [
            $"Open the opt-out page for {broker.Name}.",
            broker.RequiresListingUrl ? "Paste the listing URL from the finding." : "Search for your record using the same identifiers.",
            broker.RequiresIdVerification ? "Complete identity verification if asked (photo ID is common)." : "Submit the form and confirm the email they send.",
            string.IsNullOrWhiteSpace(broker.TypicalSla)
                ? "Recheck the listing after about a week."
                : $"Typical processing time: {broker.TypicalSla}. Recheck after that."
        ];
    }
}
