using Steamworks;

namespace Hunter.Game;

/// <summary>Steamworks init/shutdown only. Falls back silently to no-Steam when the client or native library is missing.</summary>
public sealed class SteamService : IDisposable
{
    public bool IsActive { get; private set; }

    public static SteamService TryStart()
    {
        var s = new SteamService();
        try { s.IsActive = SteamAPI.Init(); }
        catch (Exception) { s.IsActive = false; } // DllNotFound, etc.
        return s;
    }

    public void Dispose()
    {
        if (!IsActive) return;
        IsActive = false;
        try { SteamAPI.Shutdown(); } catch (Exception) { }
    }
}
