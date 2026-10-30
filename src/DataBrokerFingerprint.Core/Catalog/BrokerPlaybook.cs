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
            EmailSubject = broker.OptOutMethod == OptOutMethod.Email ? RemovalRequestTemplates.SubjectLine(subject) : null,
            EmailBody = broker.OptOutMethod == OptOutMethod.Email ? RemovalRequestTemplates.Body(subject, broker.Name) : null,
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
                :                 $"Typical processing time: {broker.TypicalSla}. Recheck after that."
        ];
    }

    public static RemovalPlaybook FromSite(UsernameSiteDefinition site)
    {
        var url = site.OptOutUrl;
        var steps = string.IsNullOrWhiteSpace(url)
            ? new[]
            {
                $"Open {site.Name} and sign in to the account that owns this profile.",
                "Use that site's privacy, account, or deletion settings — not another brand's form.",
                "Submit the request and confirm any email they send.",
                "Recheck the public profile URL after a few days."
            }
            : new[]
            {
                $"Open the {site.Name} privacy or account page (not a different site's form).",
                "Sign in if asked and submit a deletion or privacy request for this profile.",
                "Confirm any email they send.",
                "Recheck the public profile URL after a few days."
            };

        return new RemovalPlaybook
        {
            Method = OptOutMethod.Account,
            OptOutUrl = url,
            Steps = steps
        };
    }
}
