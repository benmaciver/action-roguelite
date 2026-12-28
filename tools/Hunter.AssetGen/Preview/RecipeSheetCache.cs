using System.Security.Cryptography;
using System.Text.Json;
using Hunter.AssetGen.Export;

namespace Hunter.AssetGen.Preview;

internal sealed class RecipeSheetCache : IDisposable
{
    readonly string _recipePath;
    readonly float? _scaleOverride;
    readonly FileSystemWatcher? _watcher;
    readonly object _sync = new();

    BuiltSpriteSheet _currentSheet;
    long _version = 1;
    string _lastRecipeHash;
    string? _lastError;
    bool _dirty;

    RecipeSheetCache(
        string recipePath,
        float? scaleOverride,
        BuiltSpriteSheet initialSheet,
        string initialHash)
    {
        _recipePath = recipePath;
        _scaleOverride = scaleOverride;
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
    }

    public static RecipeSheetCache Create(string recipePath, float? scaleOverride)
    {
        var initialHash = ComputeFileHash(recipePath);
        var initialSheet = AssetExporter.BuildSheet(recipePath, scaleOverride);
        return new RecipeSheetCache(recipePath, scaleOverride, initialSheet, initialHash);
    }

    public byte[] GetPngBytes()
    {
        EnsureUpToDate();
        lock (_sync)
        {
            return _currentSheet.PngBytes;
        }
    }

    public string GetMetadataJson()
    {
        EnsureUpToDate();
        lock (_sync)
        {
            return _currentSheet.MetadataJson;
        }
    }

    public (long Version, string? Error) GetVersionState()
    {
        EnsureUpToDate();
        lock (_sync)
        {
            return (_version, _lastError);
        }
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

    static string ComputeFileHash(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var hash = SHA256.HashData(stream);
        return Convert.ToHexString(hash);
    }

    public void Dispose()
    {
        _watcher?.Dispose();
    }
}
