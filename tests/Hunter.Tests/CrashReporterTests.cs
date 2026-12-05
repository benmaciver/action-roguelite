using Hunter.Sim;
using Xunit;

namespace Hunter.Tests;

public class CrashReporterTests
{
    static string TempDir() => Path.Combine(Path.GetTempPath(), "hunter-crash-" + Guid.NewGuid());

    [Fact]
    public void Crash_writes_a_log_and_crash_file_with_the_exception_details()
    {
        var dir = TempDir();
        string message;
        try { throw new InvalidOperationException("boom-marker"); }
        catch (Exception ex) { message = CrashReporter.Report(ex, dir); }

        var log = File.ReadAllText(Path.Combine(dir, "log.txt"));
        var crash = File.ReadAllText(Path.Combine(dir, "crash.txt"));
        Assert.Contains("boom-marker", log);
        Assert.Contains("InvalidOperationException", crash);
        Assert.Contains("boom-marker", crash);
        Assert.Contains(dir, message);
    }

    [Fact]
    public void Repeated_crashes_append_to_the_log_and_replace_the_crash_file()
    {
        var dir = TempDir();
        CrashReporter.Report(new Exception("first-one"), dir);
        CrashReporter.Report(new Exception("second-one"), dir);

        var log = File.ReadAllText(Path.Combine(dir, "log.txt"));
        var crash = File.ReadAllText(Path.Combine(dir, "crash.txt"));
        Assert.Contains("first-one", log);
        Assert.Contains("second-one", log);
        Assert.DoesNotContain("first-one", crash);
    }

    [Fact]
    public void Unwritable_directory_does_not_throw_and_still_returns_a_message()
    {
        var file = Path.GetTempFileName(); // a file, so a directory beneath it cannot be created
        var message = CrashReporter.Report(new Exception("x"), Path.Combine(file, "sub"));
        Assert.False(string.IsNullOrEmpty(message));
    }
}
