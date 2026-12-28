using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Hunter.AssetGen.Export;

namespace Hunter.AssetGen.Preview;

public sealed class PreviewServer : IAsyncDisposable, IDisposable
{
    readonly string _recipePath;
    readonly float? _scaleOverride;
    readonly HttpListener _listener;
    readonly FileSystemWatcher? _watcher;
    readonly CancellationTokenSource _cts = new();
    readonly Task _loopTask;
    readonly object _sync = new();

    BuiltSpriteSheet _currentSheet;
    long _version = 1;
    string _lastRecipeHash;
    string? _lastError;
    bool _dirty;

    PreviewServer(
        string recipePath,
        float? scaleOverride,
        int port,
        HttpListener listener,
        BuiltSpriteSheet initialSheet,
        string initialHash)
    {
        _recipePath = recipePath;
        _scaleOverride = scaleOverride;
        Port = port;
        BaseUri = new Uri($"http://127.0.0.1:{port}/");
        _listener = listener;
        _currentSheet = initialSheet;
        _lastRecipeHash = initialHash;

        var dir = Path.GetDirectoryName(recipePath);
        var file = Path.GetFileName(recipePath);
        if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
        {
            _watcher = new FileSystemWatcher(dir, file)
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName | NotifyFilters.CreationTime,
                EnableRaisingEvents = true
            };
            _watcher.Changed += (_, _) => MarkDirty();
            _watcher.Created += (_, _) => MarkDirty();
            _watcher.Renamed += (_, _) => MarkDirty();
        }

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

        var initialHash = ComputeFileHash(fullRecipePath);
        var initialSheet = AssetExporter.BuildSheet(fullRecipePath, scaleOverride);

        var resolvedPort = port == 0 ? AllocateEphemeralPort() : port;
        var listener = new HttpListener();
        listener.Prefixes.Add($"http://127.0.0.1:{resolvedPort}/");
        listener.Start();

        return new PreviewServer(fullRecipePath, scaleOverride, resolvedPort, listener, initialSheet, initialHash);
    }

    void MarkDirty()
    {
        lock (_sync)
        {
            _dirty = true;
        }
    }

    void EnsureUpToDate()
    {
        lock (_sync)
        {
            string currentHash;
            try
            {
                currentHash = ComputeFileHash(_recipePath);
            }
            catch (IOException)
            {
                // Transient lock while an editor is saving; retry on next poll.
                return;
            }

            if (!_dirty && currentHash == _lastRecipeHash)
            {
                return;
            }

            _dirty = false;
            if (currentHash == _lastRecipeHash && _lastError is null)
            {
                return;
            }

            try
            {
                _currentSheet = AssetExporter.BuildSheet(_recipePath, _scaleOverride);
                _lastRecipeHash = currentHash;
                _lastError = null;
                _version++;
            }
            catch (Exception ex) when (ex is IOException or JsonException or ArgumentException)
            {
                _lastError = ex.Message;
            }
        }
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
                    EnsureUpToDate();
                    byte[] png;
                    lock (_sync)
                    {
                        png = _currentSheet.PngBytes;
                    }
                    WriteBytes(resp, 200, "image/png", png);
                    break;

                case "/sheet.json":
                    EnsureUpToDate();
                    string json;
                    lock (_sync)
                    {
                        json = _currentSheet.MetadataJson;
                    }
                    WriteBytes(resp, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(json));
                    break;

                case "/api/version":
                    EnsureUpToDate();
                    long version;
                    string? error;
                    lock (_sync)
                    {
                        version = _version;
                        error = _lastError;
                    }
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

    static string ComputeFileHash(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var hash = SHA256.HashData(stream);
        return Convert.ToHexString(hash);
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
        _watcher?.Dispose();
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
        _watcher?.Dispose();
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
