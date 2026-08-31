using System.Collections.Concurrent;
using System.Net.Http;

namespace DataBrokerFingerprint.Engine;

public sealed class PrivacyHttpClient : IDisposable
{
    private const string ChromeUserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

    private const int MaxBodyChars = 512_000;

    private readonly HttpClient _client;
    private readonly SemaphoreSlim _globalGate;
    private readonly ConcurrentDictionary<string, HostGate> _hosts = new(StringComparer.OrdinalIgnoreCase);
    private readonly int _perHostConcurrency;
    private readonly TimeSpan _spacing;
    private int _disposed;

    public PrivacyHttpClient(ScanOptions options, HttpMessageHandler? handler = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        var timeout = options.RequestTimeout <= TimeSpan.Zero
            ? TimeSpan.FromSeconds(15)
            : options.RequestTimeout;
        var globalSlots = Math.Max(1, options.MaxConcurrency);
        _perHostConcurrency = Math.Max(1, options.PerHostConcurrency);
        _spacing = options.PerHostSpacing < TimeSpan.Zero ? TimeSpan.Zero : options.PerHostSpacing;
        _globalGate = new SemaphoreSlim(globalSlots);

        var ownsHandler = handler is null;
        handler ??= new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            UseCookies = false,
            AllowAutoRedirect = true,
            MaxAutomaticRedirections = 5,
            ConnectTimeout = timeout,
            PooledConnectionLifetime = TimeSpan.FromMinutes(2)
        };

        _client = new HttpClient(handler, disposeHandler: ownsHandler)
        {
            Timeout = timeout,
            MaxResponseContentBufferSize = 2_000_000
        };
        _client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", ChromeUserAgent);
        _client.DefaultRequestHeaders.TryAddWithoutValidation(
            "Accept",
            "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,*/*;q=0.8");
        _client.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Language", "en-US,en;q=0.9");
        _client.DefaultRequestHeaders.TryAddWithoutValidation("Cache-Control", "no-cache");
        _client.DefaultRequestHeaders.TryAddWithoutValidation("Pragma", "no-cache");
    }

    public Task<ScanHttpResponse> GetAsync(Uri uri, CancellationToken ct) =>
        SendAsync(HttpMethod.Get, uri, ct);

    public Task<ScanHttpResponse> HeadAsync(Uri uri, CancellationToken ct) =>
        SendAsync(HttpMethod.Head, uri, ct);

    private async Task<ScanHttpResponse> SendAsync(HttpMethod method, Uri uri, CancellationToken ct)
    {
        ObjectDisposedException.ThrowIf(_disposed != 0, this);
        ArgumentNullException.ThrowIfNull(uri);

        var host = string.IsNullOrEmpty(uri.IdnHost) ? uri.Host : uri.IdnHost;
        if (string.IsNullOrEmpty(host))
            host = uri.Host;

        await _globalGate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var gate = _hosts.GetOrAdd(host, static (_, concurrency) => new HostGate(concurrency), _perHostConcurrency);
            await gate.Slots.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                await WaitSpacingAsync(gate, ct).ConfigureAwait(false);
                using var request = new HttpRequestMessage(method, uri);
                using var response = await _client.SendAsync(
                        request,
                        HttpCompletionOption.ResponseContentRead,
                        ct)
                    .ConfigureAwait(false);

                var body = "";
                if (method != HttpMethod.Head)
                {
                    body = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                    if (body.Length > MaxBodyChars)
                        body = body[..MaxBodyChars];
                }

                var status = (int)response.StatusCode;
                var finalUri = response.RequestMessage?.RequestUri ?? uri;
                var blocked = LooksBlocked(status, body);
                return new ScanHttpResponse
                {
                    StatusCode = status,
                    Host = host,
                    Body = body,
                    FinalUri = finalUri,
                    TimedOut = false,
                    Blocked = blocked,
                    BlockReason = blocked ? BlockReason(status, body) : null
                };
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is TaskCanceledException or OperationCanceledException)
            {
                return new ScanHttpResponse
                {
                    StatusCode = 0,
                    Host = host,
                    Body = "",
                    FinalUri = uri,
                    TimedOut = true,
                    Blocked = false,
                    BlockReason = "Timed out"
                };
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException or ObjectDisposedException)
            {
                return new ScanHttpResponse
                {
                    StatusCode = 0,
                    Host = host,
                    Body = "",
                    FinalUri = uri,
                    TimedOut = false,
                    Blocked = true,
                    BlockReason = $"Request failed from {host}"
                };
            }
            finally
            {
                gate.Slots.Release();
            }
        }
        finally
        {
            _globalGate.Release();
        }
    }

    private async Task WaitSpacingAsync(HostGate gate, CancellationToken ct)
    {
        TimeSpan delay;
        lock (gate.TimeLock)
        {
            var now = DateTimeOffset.UtcNow;
            delay = gate.NextAllowed - now;
            if (delay < TimeSpan.Zero)
                delay = TimeSpan.Zero;
            gate.NextAllowed = now + delay + _spacing;
        }

        if (delay > TimeSpan.Zero)
            await Task.Delay(delay, ct).ConfigureAwait(false);
    }

    private static bool LooksBlocked(int status, string body)
    {
        if (status is 403 or 429 or 503)
            return true;
        if (string.IsNullOrEmpty(body))
            return false;

        return ContainsInsensitive(body, "captcha")
               || ContainsInsensitive(body, "cf-challenge")
               || ContainsInsensitive(body, "just a moment")
               || ContainsInsensitive(body, "access denied")
               || ContainsInsensitive(body, "enable javascript");
    }

    private static string BlockReason(int status, string body)
    {
        if (status is 403 or 429 or 503)
            return $"HTTP {status}";
        if (ContainsInsensitive(body, "captcha") || ContainsInsensitive(body, "cf-challenge") || ContainsInsensitive(body, "just a moment"))
            return "Challenge page";
        if (ContainsInsensitive(body, "access denied"))
            return "Access denied";
        if (ContainsInsensitive(body, "enable javascript"))
            return "JavaScript required";
        return "Blocked";
    }

    private static bool ContainsInsensitive(string haystack, string needle) =>
        haystack.Contains(needle, StringComparison.OrdinalIgnoreCase);

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        _client.Dispose();
        _globalGate.Dispose();
        foreach (var gate in _hosts.Values)
            gate.Dispose();
    }

    private sealed class HostGate : IDisposable
    {
        public HostGate(int concurrency) => Slots = new SemaphoreSlim(concurrency);

        public SemaphoreSlim Slots { get; }
        public object TimeLock { get; } = new();
        public DateTimeOffset NextAllowed { get; set; } = DateTimeOffset.MinValue;

        public void Dispose() => Slots.Dispose();
    }
}
