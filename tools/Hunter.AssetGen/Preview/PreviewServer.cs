using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace Hunter.AssetGen.Preview;

public sealed class PreviewServer : IAsyncDisposable, IDisposable
{
    readonly RecipeSheetCache _cache;
    readonly HttpListener _listener;
    readonly CancellationTokenSource _cts = new();
    readonly Task _loopTask;

    PreviewServer(int port, HttpListener listener, RecipeSheetCache cache)
    {
        Port = port;
        BaseUri = new Uri($"http://127.0.0.1:{port}/");
        _listener = listener;
        _cache = cache;
        _loopTask = Task.Run(() => AcceptLoopAsync(_cts.Token));
    }

    public int Port { get; }
    public Uri BaseUri { get; }

    public static PreviewServer Start(string recipePath, float? scaleOverride = null, int port = 5173)
    {
        var fullRecipePath = Path.GetFullPath(recipePath);
        if (!File.Exists(fullRecipePath))
        {
            throw new FileNotFoundException("Recipe file not found.", fullRecipePath);
        }

        var cache = RecipeSheetCache.Create(fullRecipePath, scaleOverride);
        var resolvedPort = port == 0 ? AllocateEphemeralPort() : port;
        var listener = new HttpListener();
        listener.Prefixes.Add($"http://127.0.0.1:{resolvedPort}/");
        try
        {
            listener.Start();
        }
        catch
        {
            cache.Dispose();
            listener.Close();
            throw;
        }

        return new PreviewServer(resolvedPort, listener, cache);
    }

    async Task AcceptLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            HttpListenerContext ctx;
            try
            {
                ctx = await _listener.GetContextAsync().WaitAsync(ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (HttpListenerException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }

            _ = Task.Run(() => HandleRequest(ctx), ct);
        }
    }

    void HandleRequest(HttpListenerContext ctx)
    {
        try
        {
            var path = ctx.Request.Url?.AbsolutePath ?? "/";
            var resp = ctx.Response;
            resp.Headers["Cache-Control"] = "no-store";

            switch (path)
            {
                case "/":
                case "/index.html":
                    WriteBytes(resp, 200, "text/html; charset=utf-8", Encoding.UTF8.GetBytes(PreviewHtml.Document));
                    break;

                case "/sheet.png":
                    WriteBytes(resp, 200, "image/png", _cache.GetPngBytes());
                    break;

                case "/sheet.json":
                    WriteBytes(resp, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(_cache.GetMetadataJson()));
                    break;

                case "/api/version":
                    var (version, error) = _cache.GetVersionState();
                    var payload = JsonSerializer.Serialize(new { version, error });
                    WriteBytes(resp, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(payload));
                    break;

                default:
                    WriteBytes(resp, 404, "text/plain; charset=utf-8", "Not Found"u8.ToArray());
                    break;
            }
        }
        catch (HttpListenerException)
        {
            // Client disconnected before response completed.
        }
        catch (ObjectDisposedException)
        {
            // Server shutting down.
        }
    }

    static void WriteBytes(HttpListenerResponse resp, int statusCode, string contentType, byte[] bytes)
    {
        resp.StatusCode = statusCode;
        resp.ContentType = contentType;
        resp.ContentLength64 = bytes.Length;
        resp.OutputStream.Write(bytes, 0, bytes.Length);
        resp.OutputStream.Close();
    }

    static int AllocateEphemeralPort()
    {
        using var tcp = new TcpListener(IPAddress.Loopback, 0);
        tcp.Start();
        var port = ((IPEndPoint)tcp.LocalEndpoint).Port;
        tcp.Stop();
        return port;
    }

    public void Dispose()
    {
        _cts.Cancel();
        _cache.Dispose();
        if (_listener.IsListening)
        {
            _listener.Stop();
        }
        _listener.Close();
        try
        {
            _loopTask.Wait(TimeSpan.FromSeconds(2));
        }
        catch (AggregateException)
        {
            // Expected on cancellation.
        }
        _cts.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        _cts.Cancel();
        _cache.Dispose();
        if (_listener.IsListening)
        {
            _listener.Stop();
        }
        _listener.Close();
        try
        {
            await _loopTask.WaitAsync(TimeSpan.FromSeconds(2));
        }
        catch (OperationCanceledException)
        {
            // Expected on cancellation.
        }
        _cts.Dispose();
    }
}
