using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Hunter.Sim;

public enum WindowMode
{
    Windowed = 0,
    BorderlessFullscreen = 1,
}

/// <summary>Player audio and display settings persisted as versioned JSON.</summary>
public sealed class GameSettings
{
    public const int CurrentVersion = 1;
    public const float MinCameraZoom = 0.75f;
    public const float MaxCameraZoom = 1.25f;

    public int Version { get; set; } = CurrentVersion;
    public float MasterVolume { get; set; } = 1f;
    public float SfxVolume { get; set; } = 1f;
    public float MusicVolume { get; set; } = 0.7f;
    public bool MusicEnabled { get; set; } = true;
    public WindowMode WindowMode { get; set; } = WindowMode.Windowed;
    public bool VSync { get; set; } = true;
    public float CameraZoom { get; set; } = 1f;
    public Difficulty Difficulty { get; set; } = Difficulty.Normal;

    public GameSettings Clamped() => new()
    {
        Version = CurrentVersion,
        MasterVolume = Math.Clamp(MasterVolume, 0f, 1f),
        SfxVolume = Math.Clamp(SfxVolume, 0f, 1f),
        MusicVolume = Math.Clamp(MusicVolume, 0f, 1f),
        MusicEnabled = MusicEnabled,
        WindowMode = Enum.IsDefined(WindowMode) ? WindowMode : WindowMode.Windowed,
        VSync = VSync,
        CameraZoom = Math.Clamp(CameraZoom, MinCameraZoom, MaxCameraZoom),
        Difficulty = Tuning.NormalizeDifficulty(Difficulty),
    };
}

/// <summary>Versioned JSON persistence in the OS user-data folder using atomic temp-file writes.</summary>
public static partial class UserDataStore
{
    static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static string DefaultDirectory() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Hunter");

    public static void SaveSettings(GameSettings settings, string? directory = null)
    {
        var dir = directory ?? DefaultDirectory();
        var sanitized = settings.Clamped();
        WriteJsonAtomic(Path.Combine(dir, "settings.json"), sanitized);
    }

    public static GameSettings LoadSettings(string? directory = null)
    {
        var dir = directory ?? DefaultDirectory();
        var loaded = TryLoadVersioned<GameSettings>(Path.Combine(dir, "settings.json"), GameSettings.CurrentVersion);
        return loaded?.Clamped() ?? new GameSettings();
    }

    static T? TryLoadVersioned<T>(string path, int currentVersion) where T : class
    {
        if (!File.Exists(path)) return null;
        try
        {
            var json = File.ReadAllText(path, Encoding.UTF8);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
            var version = doc.RootElement.TryGetProperty("version", out var vProp) && vProp.TryGetInt32(out var v)
                ? v
                : 0;
            if (version < 0 || version > currentVersion) return null;
            return JsonSerializer.Deserialize<T>(json, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    static void WriteJsonAtomic<T>(string targetPath, T value)
    {
        var dir = Path.GetDirectoryName(targetPath)!;
        Directory.CreateDirectory(dir);
        var tempPath = Path.Combine(dir, $"{Path.GetFileName(targetPath)}.tmp.{Guid.NewGuid():N}");
        var json = JsonSerializer.Serialize(value, JsonOptions);
        try
        {
            using (var fs = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(fs, new UTF8Encoding(false)))
            {
                writer.Write(json);
                writer.Flush();
                fs.Flush(flushToDisk: true);
            }
            File.Move(tempPath, targetPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                try { File.Delete(tempPath); } catch { }
            }
        }
    }
}
