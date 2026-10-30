using System.Net;
using System.Text;
using DataBrokerFingerprint.Core.Catalog;
using DataBrokerFingerprint.Core.Models;
using DataBrokerFingerprint.Core.Privacy;
using DataBrokerFingerprint.Engine;

namespace DataBrokerFingerprint.Tests;

public sealed class ScanOrchestratorTests
{
    [Fact]
    public void PrivacyHttpClient_Constructs_WithInjectedHandler()
    {
        using var handler = new FakeHandler();
        using var client = new PrivacyHttpClient(new ScanOptions { SearchBreaches = false }, handler);
        Assert.NotNull(client);
    }

    [Fact(Timeout = 120000)]
    public async Task Run_WithFakeHandler_KeepsFindingsInMemory_DoesNotConfirmMissingGitHub()
    {
        var catalog = BrokerCatalog.LoadEmbedded();
        using var session = new EphemeralSession();
        session.Subject.FirstName = "Jane";
        session.Subject.LastName = "Doe";
        session.Subject.City = "Austin";
        session.Subject.State = "TX";
        session.Subject.Country = "US";
        session.Subject.Emails.Add("jane.doe@example.test");
        session.Subject.Usernames.Add("this-user-should-not-exist-xyz");
        session.Consent.IsSelfOrAuthorized = true;
        session.Consent.UnderstandsThirdPartiesReceiveIdentifiers = true;
        session.Options.SearchBreaches = false;
        session.Options.SearchPeopleSearch = true;
        session.Options.SearchUsernames = true;
        session.Options.SearchDataBrokers = false;
        session.Options.SearchEmailPresence = false;
        session.Options.SearchWeb = false;
        session.Options.SearchPhones = false;
        session.Options.SearchSocial = false;
        session.Options.SearchPublicRecords = false;
        session.Options.PerHostSpacing = TimeSpan.Zero;
        session.Options.RequestTimeout = TimeSpan.FromSeconds(5);

        var progress = new CollectingProgress();
        using var handler = new FakeHandler();
        var orchestrator = new ScanOrchestrator(catalog, handler);

        var exception = await Record.ExceptionAsync(() =>
            orchestrator.RunAsync(session, progress, CancellationToken.None));

        Assert.Null(exception);

        var findings = session.Result.Findings;
        Assert.NotNull(findings);

        Assert.True(
            findings.Any(static f =>
                f.Category == FindingCategory.PeopleSearch
                || f.SourceId.Contains("truepeople", StringComparison.OrdinalIgnoreCase)
                || f.SourceId.Contains("fastpeople", StringComparison.OrdinalIgnoreCase)
                || (!f.WasFetched && f.ListingUri is not null)),
            "Expected at least one people-search or constructed finding in memory.");

        Assert.DoesNotContain(
            findings,
            static f =>
                f.Confidence == FindingConfidence.Confirmed
                && (f.SourceId.Contains("github", StringComparison.OrdinalIgnoreCase)
                    || f.SourceName.Contains("GitHub", StringComparison.OrdinalIgnoreCase)));

        foreach (var item in progress.Snapshot())
        {
            AssertNoSubjectLeak(item.ModuleId);
            AssertNoSubjectLeak(item.ModuleDisplayName);
            AssertNoSubjectLeak(item.SourceDisplayName);
            AssertNoSubjectLeak(item.Message);
        }
    }

    private static void AssertNoSubjectLeak(string? text)
    {
        Assert.DoesNotContain("Jane", text ?? "", StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("jane.doe@example.test", text ?? "", StringComparison.OrdinalIgnoreCase);
    }

    private sealed class CollectingProgress : IProgress<ScanProgress>
    {
        private readonly List<ScanProgress> _items = [];

        public void Report(ScanProgress value)
        {
            lock (_items)
                _items.Add(value);
        }

        public IReadOnlyList<ScanProgress> Snapshot()
        {
            lock (_items)
                return [.. _items];
        }
    }
}

internal sealed class FakeHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var uri = request.RequestUri;
        var host = uri?.Host ?? "";
        var url = uri?.ToString() ?? "";

        if (host.Contains("truepeoplesearch", StringComparison.OrdinalIgnoreCase)
            || host.Contains("fastpeoplesearch", StringComparison.OrdinalIgnoreCase))
        {
            const string html =
                "<html><body><h1>Jane Doe</h1><p>Lives in Austin, TX. Age 34. Related to. Past addresses. Phone.</p></body></html>";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                RequestMessage = request,
                Content = new StringContent(html, Encoding.UTF8, "text/html")
            });
        }

        if (host.Contains("github.com", StringComparison.OrdinalIgnoreCase)
            && url.Contains("this-user-should-not-exist-xyz", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)
            {
                RequestMessage = request,
                Content = new StringContent("Not Found", Encoding.UTF8, "text/plain")
            });
        }

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            RequestMessage = request,
            Content = new StringContent("Not Found", Encoding.UTF8, "text/plain")
        });
    }
}
