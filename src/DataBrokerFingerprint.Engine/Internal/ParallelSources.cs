namespace DataBrokerFingerprint.Engine;

internal static class ParallelSources
{
    public static async Task RunAsync<T>(
        IReadOnlyList<T> sources,
        ScanContext context,
        IScanModule module,
        Func<T, string> displayName,
        Func<T, CancellationToken, Task> action,
        CancellationToken cancellationToken)
    {
        if (sources.Count == 0)
            return;

        var done = 0;
        var total = sources.Count;
        var tasks = new Task[sources.Count];
        for (var i = 0; i < sources.Count; i++)
        {
            var source = sources[i];
            tasks[i] = InvokeAsync(source);
        }

        await Task.WhenAll(tasks).ConfigureAwait(false);
        return;

        async Task InvokeAsync(T source)
        {
            if (cancellationToken.IsCancellationRequested)
                return;

            var name = displayName(source);
            try
            {
                context.Report(module.Id, module.DisplayName, name, "Checking source", Volatile.Read(ref done), total);
                await action(source, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Keep partial results.
            }
            catch (Exception ex)
            {
                context.Report(
                    module.Id,
                    module.DisplayName,
                    name,
                    PrivacySanitizer.ExceptionMessage(ex),
                    Volatile.Read(ref done),
                    total);
            }
            finally
            {
                var n = Interlocked.Increment(ref done);
                context.Report(module.Id, module.DisplayName, name, "Source finished", n, total);
            }
        }
    }
}
