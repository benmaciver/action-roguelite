using Hunter.Sim;

namespace Hunter.Tests;

public class PersistenceTests
{
    static string TempDir() => Path.Combine(Path.GetTempPath(), "hunter-persist-" + Guid.NewGuid());

    [Fact]
    public void Settings_round_trip_preserves_all_fields()
    {
        var dir = TempDir();
        var original = new GameSettings
        {
            MasterVolume = 0.8f,
            SfxVolume = 0.55f,
            MusicVolume = 0.35f,
            MusicEnabled = false,
            WindowMode = WindowMode.BorderlessFullscreen,
            VSync = false,
            CameraZoom = 1.15f,
            Difficulty = Difficulty.Brutal,
        };

        UserDataStore.SaveSettings(original, dir);
        var loaded = UserDataStore.LoadSettings(dir);

        Assert.Equal(GameSettings.CurrentVersion, loaded.Version);
        Assert.Equal(0.8f, loaded.MasterVolume, 0.001f);
        Assert.Equal(0.55f, loaded.SfxVolume, 0.001f);
        Assert.Equal(0.35f, loaded.MusicVolume, 0.001f);
        Assert.False(loaded.MusicEnabled);
        Assert.Equal(WindowMode.BorderlessFullscreen, loaded.WindowMode);
        Assert.False(loaded.VSync);
        Assert.Equal(1.15f, loaded.CameraZoom, 0.001f);
        Assert.Equal(Difficulty.Brutal, loaded.Difficulty);
    }

    [Fact]
    public void Settings_clamps_camera_zoom_to_valid_range_and_defaults_to_one()
    {
        var defaults = new GameSettings();
        Assert.Equal(1f, defaults.CameraZoom, 0.001f);

        var low = new GameSettings { CameraZoom = 0.2f }.Clamped();
        Assert.Equal(0.75f, low.CameraZoom, 0.001f);

        var high = new GameSettings { CameraZoom = 2.0f }.Clamped();
        Assert.Equal(1.25f, high.CameraZoom, 0.001f);
    }

    [Fact]
    public void Best_run_round_trips_and_only_replaces_when_waves_or_tiebreak_time_improves()
    {
        var dir = TempDir();
        Assert.Null(UserDataStore.LoadBestRun(dir));

        var first = UserDataStore.RecordRunIfBest(new RunSummary(45.5f, 2, 111), dir);
        Assert.True(first.IsNewBest);
        Assert.Equal(2, first.Best.WavesCleared);
        Assert.Equal(45.5f, first.Best.SurvivalTimeSeconds, 0.001f);
        Assert.Equal(111, first.Best.Seed);

        var worse = UserDataStore.RecordRunIfBest(new RunSummary(90f, 1, 222), dir);
        Assert.False(worse.IsNewBest);
        Assert.Equal(2, worse.Best.WavesCleared);
        Assert.Equal(111, worse.Best.Seed);

        var tiedWavesBetterTime = UserDataStore.RecordRunIfBest(new RunSummary(60.25f, 2, 333), dir);
        Assert.True(tiedWavesBetterTime.IsNewBest);
        Assert.Equal(2, tiedWavesBetterTime.Best.WavesCleared);
        Assert.Equal(60.25f, tiedWavesBetterTime.Best.SurvivalTimeSeconds, 0.001f);
        Assert.Equal(333, tiedWavesBetterTime.Best.Seed);

        var tiedWavesWorseTime = UserDataStore.RecordRunIfBest(new RunSummary(50f, 2, 444), dir);
        Assert.False(tiedWavesWorseTime.IsNewBest);
        Assert.Equal(60.25f, tiedWavesWorseTime.Best.SurvivalTimeSeconds, 0.001f);
        Assert.Equal(333, tiedWavesWorseTime.Best.Seed);

        var exactTie = UserDataStore.RecordRunIfBest(new RunSummary(60.25f, 2, 555), dir);
        Assert.False(exactTie.IsNewBest);
        Assert.Equal(333, exactTie.Best.Seed);

        var reloaded = UserDataStore.LoadBestRun(dir);
        Assert.NotNull(reloaded);
        Assert.Equal(BestRunRecord.CurrentVersion, reloaded!.Version);
        Assert.Equal(60.25f, reloaded.SurvivalTimeSeconds, 0.001f);
        Assert.Equal(2, reloaded.WavesCleared);
        Assert.Equal(333, reloaded.Seed);
    }

    [Fact]
    public void Atomic_write_overwrites_cleanly_without_leaving_temp_files()
    {
        var dir = TempDir();
        UserDataStore.SaveSettings(new GameSettings { SfxVolume = 0.2f }, dir);
        UserDataStore.SaveSettings(new GameSettings { SfxVolume = 0.9f }, dir);

        var files = Directory.GetFiles(dir);
        Assert.Single(files);
        Assert.Equal("settings.json", Path.GetFileName(files[0]));
        Assert.Equal(0.9f, UserDataStore.LoadSettings(dir).SfxVolume, 0.001f);
    }

    [Fact]
    public void Version_handling_migrates_legacy_and_rejects_future_or_corrupt_files()
    {
        var dir = TempDir();
        Directory.CreateDirectory(dir);
        var settingsPath = Path.Combine(dir, "settings.json");
        var bestPath = Path.Combine(dir, "best-run.json");

        // Missing files -> defaults / null
        var defaults = UserDataStore.LoadSettings(dir);
        Assert.True(defaults.MusicEnabled);
        Assert.True(defaults.VSync);
        Assert.Null(UserDataStore.LoadBestRun(dir));

        // Legacy (v0 / missing version) -> migrates valid fields and upgrades version
        File.WriteAllText(settingsPath, """{"sfxVolume": 0.4, "vSync": false, "masterVolume": 2.5}""");
        var migrated = UserDataStore.LoadSettings(dir);
        Assert.Equal(GameSettings.CurrentVersion, migrated.Version);
        Assert.Equal(0.4f, migrated.SfxVolume, 0.001f);
        Assert.False(migrated.VSync);
        Assert.Equal(1f, migrated.MasterVolume, 0.001f); // clamped

        // Future unsupported version -> falls back to defaults / null
        File.WriteAllText(settingsPath, """{"version": 99, "sfxVolume": 0.1}""");
        File.WriteAllText(bestPath, """{"version": 99, "wavesCleared": 50, "survivalTimeSeconds": 999, "seed": 1}""");
        Assert.Equal(1f, UserDataStore.LoadSettings(dir).SfxVolume, 0.001f);
        Assert.Null(UserDataStore.LoadBestRun(dir));

        // Corrupt JSON -> falls back to defaults / null without throwing
        File.WriteAllText(settingsPath, "{not valid json");
        File.WriteAllText(bestPath, "[]");
        Assert.Equal(GameSettings.CurrentVersion, UserDataStore.LoadSettings(dir).Version);
        Assert.Null(UserDataStore.LoadBestRun(dir));
    }

    [Fact]
    public void Settings_difficulty_defaults_and_clamps_invalid_values_to_normal()
    {
        var dir = TempDir();
        Directory.CreateDirectory(dir);
        var settingsPath = Path.Combine(dir, "settings.json");

        // Missing file -> Normal
        Assert.Equal(Difficulty.Normal, UserDataStore.LoadSettings(dir).Difficulty);

        // Missing difficulty property -> Normal
        File.WriteAllText(settingsPath, """{"version": 1, "sfxVolume": 0.5}""");
        var missingDiff = UserDataStore.LoadSettings(dir);
        Assert.Equal(Difficulty.Normal, missingDiff.Difficulty);
        Assert.Equal(0.5f, missingDiff.SfxVolume, 0.001f);

        // Out-of-range numeric enum -> Normal while preserving other fields
        File.WriteAllText(settingsPath, """{"version": 1, "sfxVolume": 0.6, "difficulty": 99}""");
        var numericInvalid = UserDataStore.LoadSettings(dir);
        Assert.Equal(Difficulty.Normal, numericInvalid.Difficulty);
        Assert.Equal(0.6f, numericInvalid.SfxVolume, 0.001f);

        // Unknown string enum -> falls back to Normal
        File.WriteAllText(settingsPath, """{"version": 1, "difficulty": "nightmare"}""");
        Assert.Equal(Difficulty.Normal, UserDataStore.LoadSettings(dir).Difficulty);
    }

    [Fact]
    public void Best_run_records_are_stored_independently_per_difficulty()
    {
        var dir = TempDir();

        var normal = UserDataStore.RecordRunIfBest(new RunSummary(120f, 5, 101, Difficulty.Normal), dir);
        var hard = UserDataStore.RecordRunIfBest(new RunSummary(80f, 2, 202, Difficulty.Hard), dir);
        var brutal = UserDataStore.RecordRunIfBest(new RunSummary(35f, 1, 303, Difficulty.Brutal), dir);

        Assert.True(normal.IsNewBest);
        Assert.True(hard.IsNewBest);
        Assert.True(brutal.IsNewBest);

        Assert.Equal(5, UserDataStore.LoadBestRun(Difficulty.Normal, dir)!.WavesCleared);
        Assert.Equal(2, UserDataStore.LoadBestRun(Difficulty.Hard, dir)!.WavesCleared);
        Assert.Equal(1, UserDataStore.LoadBestRun(Difficulty.Brutal, dir)!.WavesCleared);

        var worseHard = UserDataStore.RecordRunIfBest(new RunSummary(99f, 1, 203, Difficulty.Hard), dir);
        Assert.False(worseHard.IsNewBest);
        Assert.Equal(202, worseHard.Best.Seed);

        var betterHard = UserDataStore.RecordRunIfBest(new RunSummary(70f, 3, 204, Difficulty.Hard), dir);
        Assert.True(betterHard.IsNewBest);
        Assert.Equal(3, UserDataStore.LoadBestRun(Difficulty.Hard, dir)!.WavesCleared);
        Assert.Equal(101, UserDataStore.LoadBestRun(Difficulty.Normal, dir)!.Seed);
        Assert.Equal(303, UserDataStore.LoadBestRun(Difficulty.Brutal, dir)!.Seed);
    }

    [Fact]
    public void Legacy_single_record_best_run_migrates_into_normal_slot()
    {
        var dir = TempDir();
        Directory.CreateDirectory(dir);
        var bestPath = Path.Combine(dir, "best-run.json");
        File.WriteAllText(bestPath, """{"version": 1, "survivalTimeSeconds": 75.5, "wavesCleared": 4, "seed": 42}""");

        var normal = UserDataStore.LoadBestRun(Difficulty.Normal, dir);
        Assert.NotNull(normal);
        Assert.Equal(4, normal!.WavesCleared);
        Assert.Equal(75.5f, normal.SurvivalTimeSeconds, 0.001f);
        Assert.Equal(42, normal.Seed);

        Assert.Null(UserDataStore.LoadBestRun(Difficulty.Hard, dir));
        Assert.Null(UserDataStore.LoadBestRun(Difficulty.Brutal, dir));

        var hard = UserDataStore.RecordRunIfBest(new RunSummary(30f, 2, 99, Difficulty.Hard), dir);
        Assert.True(hard.IsNewBest);

        var normalAfterHardSave = UserDataStore.LoadBestRun(Difficulty.Normal, dir);
        Assert.NotNull(normalAfterHardSave);
        Assert.Equal(4, normalAfterHardSave!.WavesCleared);
        Assert.Equal(42, normalAfterHardSave.Seed);
        Assert.Equal(2, UserDataStore.LoadBestRun(Difficulty.Hard, dir)!.WavesCleared);
    }
}
