using System.Text;
using System.Text.Json;

namespace Hunter.Sim;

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

public static partial class UserDataStore
{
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
        return records.TryGetValue(Tuning.NormalizeDifficulty(difficulty), out var record) ? record : null;
    }

    public static void SaveBestRun(BestRunRecord record, string? directory = null) =>
        SaveBestRun(record, Difficulty.Normal, directory);

    public static void SaveBestRun(BestRunRecord record, Difficulty difficulty, string? directory = null)
    {
        var dir = directory ?? DefaultDirectory();
        var path = Path.Combine(dir, "best-run.json");
        var records = LoadBestRunRecords(path);
        records[Tuning.NormalizeDifficulty(difficulty)] = SanitizeBestRun(record);
        WriteJsonAtomic(path, new BestRunsFile
        {
            Version = BestRunsFileVersion,
            Records = records,
        });
    }

    public static (BestRunRecord Best, bool IsNewBest) RecordRunIfBest(RunSummary summary, string? directory = null)
    {
        var difficulty = Tuning.NormalizeDifficulty(summary.Difficulty);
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
}
