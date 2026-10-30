using System.Net;
using System.Text;
using DataBrokerFingerprint.Core.Models;
using DataBrokerFingerprint.Core.Privacy;

namespace DataBrokerFingerprint.Core.Reporting;

/// <summary>
/// Builds an optional report the user explicitly saves. Callers must not write this anywhere
/// except a path the user just picked in a Save dialog.
/// </summary>
public static class ReportRenderer
{
    public static string ToMarkdown(EphemeralSession session)
    {
        session.ThrowIfWiped();
        var sb = new StringBuilder();
        sb.AppendLine($"# {AppInfo.ProductName}");
        sb.AppendLine();
        sb.AppendLine($"Generated: {DateTimeOffset.Now:yyyy-MM-dd HH:mm zzz}");
        sb.AppendLine("This file was exported by you. The application does not keep a copy.");
        sb.AppendLine();
        sb.AppendLine("## Subject (session)");
        sb.AppendLine($"- Name: {WebUtility.HtmlEncode(session.Subject.FullName)}");
        if (session.Subject.HasLocation || !string.IsNullOrWhiteSpace(session.Subject.Country))
            sb.AppendLine($"- Location: {string.Join(", ", new[] { session.Subject.City, session.Subject.State, session.Subject.PostalCode, session.Subject.Country }.Where(static s => !string.IsNullOrWhiteSpace(s)))}");
        foreach (var email in session.Subject.NormalizedEmails())
            sb.AppendLine($"- Email: {email}");
        foreach (var phone in session.Subject.Phones.Where(static p => p.Length > 0))
            sb.AppendLine($"- Phone: {phone}");
        foreach (var user in session.Subject.NormalizedUsernames())
            sb.AppendLine($"- Username: {user}");
        sb.AppendLine();

        var summary = session.Result.Summary;
        sb.AppendLine("## Fingerprint");
        sb.AppendLine($"- Findings: {summary.TotalFindings} (confirmed {summary.Confirmed}, likely {summary.Likely}, possible {summary.Possible})");
        sb.AppendLine($"- Sources checked: {summary.SourcesChecked} · blocked: {summary.SourcesBlocked}");
        sb.AppendLine($"- Removal actions available: {summary.RemovalActions}");
        sb.AppendLine();
        sb.AppendLine("## Findings");
        foreach (var finding in session.Result.Findings)
        {
            sb.AppendLine($"### {finding.SourceName} — {finding.Confidence}");
            sb.AppendLine($"- Category: {finding.Category}");
            sb.AppendLine($"- {finding.Title}");
            if (!string.IsNullOrWhiteSpace(finding.Summary))
                sb.AppendLine($"- {finding.Summary}");
            if (finding.ListingUri is not null)
                sb.AppendLine($"- Listing: {finding.ListingUri}");
            if (finding.OptOutUri is not null)
                sb.AppendLine($"- Opt-out: {finding.OptOutUri}");
            if (finding.Removal?.Steps.Count > 0)
            {
                sb.AppendLine("- Steps:");
                foreach (var step in finding.Removal.Steps)
                    sb.AppendLine($"  1. {step}");
            }
            sb.AppendLine();
        }

        return sb.ToString();
    }

    public static async Task WriteUserChosenFileAsync(string path, string contents, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var full = Path.GetFullPath(path);
        foreach (var forbidden in NoPersistenceGuard.ForbiddenDirectories())
        {
            if (full.StartsWith(Path.GetFullPath(forbidden), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Refusing to write into an application data folder.");
        }

        await File.WriteAllTextAsync(full, contents, cancellationToken).ConfigureAwait(false);
    }
}
