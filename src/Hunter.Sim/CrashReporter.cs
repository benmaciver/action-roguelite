using System.Text;

namespace Hunter.Sim;

/// <summary>Writes a local log (appended) and crash file (replaced) for an unhandled exception. Never throws.</summary>
public static class CrashReporter
{
    /// <returns>Player-facing message describing the crash and where the files are.</returns>
    public static string Report(Exception exception, string directory)
    {
        var text = $"[{DateTime.UtcNow:O}] {exception}{Environment.NewLine}";
        try
        {
            Directory.CreateDirectory(directory);
            File.AppendAllText(Path.Combine(directory, "log.txt"), text, Encoding.UTF8);
            File.WriteAllText(Path.Combine(directory, "crash.txt"), text, Encoding.UTF8);
            return $"The game crashed: {exception.Message}\n\nDetails were saved to:\n{directory}";
        }
        catch
        {
            return $"The game crashed: {exception.Message}\n\nThe crash details could not be saved.";
        }
    }

    public static string DefaultDirectory() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Hunter", "logs");
}
