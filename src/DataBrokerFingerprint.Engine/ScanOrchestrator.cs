using System.Diagnostics;

namespace DataBrokerFingerprint.Engine;

public sealed class ScanOrchestrator
{
    private readonly BrokerCatalog _catalog;
    private readonly HttpMessageHandler? _handler;
    private readonly IReadOnlyList<IScanModule> _modules;

    public ScanOrchestrator(BrokerCatalog catalog, HttpMessageHandler? handler = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        _catalog = catalog;
        _handler = handler;
        _modules =
        [
            new PeopleSearchModule(),
            new DataBrokerModule(),
            new UsernameModule(),
            new EmailPresenceModule(),
            new WebSearchModule(),
            new PhoneModule(),
            new SocialSurfaceModule(),
            new BreachModule(),
            new PublicRecordModule()
        ];
    }

    public IReadOnlyList<IScanModule> Modules => _modules;

    public async Task<ScanResult> RunAsync(
        EphemeralSession session,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(session);
        session.ThrowIfWiped();
        if (!session.Consent.CanStartScan || !session.Subject.HasMinimumIdentity)
            throw new InvalidOperationException("Scan cannot start until consent is confirmed and a minimum identity is provided.");

        var clock = Stopwatch.StartNew();
        session.Result.Phase = ScanPhase.Running;
        session.Result.Error = null;

        using var http = new PrivacyHttpClient(session.Options, _handler);
        var findings = new ConcurrentBag<Finding>();
        var context = new ScanContext
        {
            Session = session,
            Catalog = _catalog,
            Http = http,
            Progress = progress,
            Findings = findings
        };

        var phase = ScanPhase.Completed;
        string? error = null;

        try
        {
            var enabled = _modules
                .Where(m => session.Options.ModuleEnabled(m.Id) && m.CanRun(session.Subject, session.Options, session.Consent))
                .ToArray();

            var gate = new SemaphoreSlim(Math.Max(1, session.Options.MaxConcurrency));
            var tasks = new List<Task>(enabled.Length);
            try
            {
                foreach (var module in enabled)
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
                    var captured = module;
                    tasks.Add(RunModuleAsync(captured, context, gate, cancellationToken));
                }

                await Task.WhenAll(tasks).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Stop scheduling; keep partial results from modules already running.
            }
            finally
            {
                if (tasks.Count > 0)
                {
                    try
                    {
                        await Task.WhenAll(tasks).ConfigureAwait(false);
                    }
                    catch (Exception)
                    {
                        // Module runners swallow their own failures.
                    }
                }

                gate.Dispose();
            }
        }
        catch (OperationCanceledException)
        {
            phase = ScanPhase.Completed;
        }
        catch (Exception ex)
        {
            phase = ScanPhase.Failed;
            error = PrivacySanitizer.ExceptionMessage(ex);
        }

        var deduped = Dedup(findings);
        session.ReplaceFindings(deduped, context.SourcesChecked, context.SourcesBlocked);
        session.Result.Duration = clock.Elapsed;
        if (phase == ScanPhase.Failed)
        {
            session.Result.Phase = ScanPhase.Failed;
            session.Result.Error = error;
        }

        return session.Result;
    }

    private static async Task RunModuleAsync(
        IScanModule module,
        ScanContext context,
        SemaphoreSlim gate,
        CancellationToken cancellationToken)
    {
        try
        {
            context.Report(module.Id, module.DisplayName, module.DisplayName, "Starting module", 0, 1);
            await module.RunAsync(context, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Keep whatever this module already added.
        }
        catch (Exception ex)
        {
            context.Report(
                module.Id,
                module.DisplayName,
                module.DisplayName,
                PrivacySanitizer.ExceptionMessage(ex),
                1,
                1);
        }
        finally
        {
            gate.Release();
        }
    }

    private static List<Finding> Dedup(IEnumerable<Finding> findings)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var list = new List<Finding>();
        foreach (var finding in findings.OrderBy(Rank).ThenBy(static f => f.SourceName, StringComparer.OrdinalIgnoreCase))
        {
            var key = finding.SourceId + "\n" + (finding.ListingUri?.AbsoluteUri ?? "");
            if (!seen.Add(key))
                continue;
            list.Add(finding);
        }

        return list;
    }

    private static int Rank(Finding finding) => finding.Confidence switch
    {
        FindingConfidence.Confirmed => 0,
        FindingConfidence.Likely => 1,
        FindingConfidence.Possible => 2,
        _ => 3
    };
}
