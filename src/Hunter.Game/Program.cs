using Hunter.Game;
using Hunter.Sim;

using var steam = SteamService.TryStart();
try
{
    using var game = new HunterGame();
    game.Run();
}
catch (Exception ex)
{
    MessageBox.ShowError("Hunter crashed", CrashReporter.Report(ex, CrashReporter.DefaultDirectory()));
    Environment.ExitCode = 1;
}
