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

    public int Version { get; set; } = CurrentVersion;
    public float MasterVolume { get; set; } = 1f;
    public float SfxVolume { get; set; } = 1f;
    public float MusicVolume { get; set; } = 0.7f;
    public bool MusicEnabled { get; set; } = true;
    public WindowMode WindowMode { get; set; } = WindowMode.Windowed;
    public bool VSync { get; set; } = true;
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
        Difficulty = Enum.IsDefined(Difficulty) ? Difficulty : Difficulty.Normal,
    };
}

/// <summary>Best recorded run persisted as versioned JSON.</summary>
public sealed class BestRunRecord
{
    public const int CurrentVersion = 1;

    public int Version { get; set; } = CurrentVersion;
    public float SurvivalTimeSeconds { get; set; }
    public int WavesCleared { get; set; }
    public int Seed { get; set; }

    public bool IsBeatenBy(RunSummary candidate) =>
        candidate.WavesCleared > WavesCleared ||
        (candidate.WavesCleared == WavesCleared && candidate.SurvivalTimeSeconds > SurvivalTimeSeconds);
}

/// <summary>Versioned JSON persistence in the OS user-data folder using atomic temp-file writes.</summary>
public static class UserDataStore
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

    const int BestRunsFileVersion = 2;

    sealed class BestRunsFile
    {
        public int Version { get; set; } = BestRunsFileVersion;
        public Dictionary<Difficulty, BestRunRecord> Records { get; set; } = new();
    }

    public static BestRunRecord? LoadBestRun(string? directory = null) =>
        LoadBestRun(Difficulty.Normal, directory);

    public static BestRunRecord? LoadBestRun(Difficulty difficulty, string? directory = null)
    {
        var dir = directory ?? DefaultDirectory();
        var records = LoadBestRunRecords(Path.Combine(dir, "best-run.json"));
        return records.TryGetValue(NormalizeDifficulty(difficulty), out var record) ? record : null;
    }

    public static void SaveBestRun(BestRunRecord record, string? directory = null) =>
        SaveBestRun(record, Difficulty.Normal, directory);

    public static void SaveBestRun(BestRunRecord record, Difficulty difficulty, string? directory = null)
    {
        var dir = directory ?? DefaultDirectory();
        var path = Path.Combine(dir, "best-run.json");
        var records = LoadBestRunRecords(path);
        records[NormalizeDifficulty(difficulty)] = SanitizeBestRun(record);
        WriteJsonAtomic(path, new BestRunsFile
        {
            Version = BestRunsFileVersion,
            Records = records,
        });
    }

    public static (BestRunRecord Best, bool IsNewBest) RecordRunIfBest(RunSummary summary, string? directory = null)
    {
        var difficulty = NormalizeDifficulty(summary.Difficulty);
        var existing = LoadBestRun(difficulty, directory);
        if (existing != null && !existing.IsBeatenBy(summary))
            return (existing, false);

        var updated = new BestRunRecord
        {
            Version = BestRunRecord.CurrentVersion,
            SurvivalTimeSeconds = Math.Max(0f, summary.SurvivalTimeSeconds),
            WavesCleared = Math.Max(0, summary.WavesCleared),
            Seed = summary.Seed,
        };
        SaveBestRun(updated, difficulty, directory);
        return (updated, true);
    }

    static Difficulty NormalizeDifficulty(Difficulty difficulty) =>
        Enum.IsDefined(difficulty) ? difficulty : Difficulty.Normal;

    static BestRunRecord SanitizeBestRun(BestRunRecord record) => new()
    {
        Version = BestRunRecord.CurrentVersion,
        SurvivalTimeSeconds = Math.Max(0f, record.SurvivalTimeSeconds),
        WavesCleared = Math.Max(0, record.WavesCleared),
        Seed = record.Seed,
    };

    static Dictionary<Difficulty, BestRunRecord> LoadBestRunRecords(string path)
    {
        var result = new Dictionary<Difficulty, BestRunRecord>();
        if (!File.Exists(path)) return result;
        try
        {
            var json = File.ReadAllText(path, Encoding.UTF8);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return result;

            var version = doc.RootElement.TryGetProperty("version", out var vProp) && vProp.TryGetInt32(out var v)
                ? v
                : 0;
            if (version < 0 || version > BestRunsFileVersion) return result;

            if (doc.RootElement.TryGetProperty("records", out var recordsProp))
            {
                if (recordsProp.ValueKind != JsonValueKind.Object) return result;
                foreach (var entry in recordsProp.EnumerateObject())
                {
                    if (!Enum.TryParse<Difficulty>(entry.Name, ignoreCase: true, out var difficulty) ||
                        !Enum.IsDefined(difficulty))
                        continue;
                    var parsed = JsonSerializer.Deserialize<BestRunRecord>(entry.Value.GetRawText(), JsonOptions);
                    if (parsed != null)
                        result[difficulty] = SanitizeBestRun(parsed);
                }
                return result;
            }

            if (version <= BestRunRecord.CurrentVersion)
            {
                var legacy = JsonSerializer.Deserialize<BestRunRecord>(json, JsonOptions);
                if (legacy != null)
                    result[Difficulty.Normal] = SanitizeBestRun(legacy);
            }
        }
        catch
        {
            return new Dictionary<Difficulty, BestRunRecord>();
        }
        return result;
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
