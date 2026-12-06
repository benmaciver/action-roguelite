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
}
