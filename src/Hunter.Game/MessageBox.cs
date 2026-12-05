using System.Reflection;
using System.Runtime.InteropServices;

namespace Hunter.Game;

static class MessageBox
{
    static MessageBox()
    {
        NativeLibrary.SetDllImportResolver(typeof(MessageBox).Assembly, (name, asm, path) =>
        {
            if (name != "SDL2") return IntPtr.Zero;
            string[] candidates = OperatingSystem.IsWindows() ? new[] { "SDL2.dll" }
                : OperatingSystem.IsMacOS() ? new[] { "libSDL2.dylib" }
                : new[] { "libSDL2-2.0.so.0", "libSDL2.so" };
            foreach (var c in candidates)
                if (NativeLibrary.TryLoad(c, asm, path, out var h)) return h;
            return IntPtr.Zero;
        });
    }

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl, EntryPoint = "SDL_ShowSimpleMessageBox")]
    static extern int SDL_ShowSimpleMessageBox(uint flags, [MarshalAs(UnmanagedType.LPUTF8Str)] string title,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string message, IntPtr window);

    public static void ShowError(string title, string message)
    {
        Console.Error.WriteLine(message);
        try { SDL_ShowSimpleMessageBox(0x10 /* error */, title, message, IntPtr.Zero); }
        catch (Exception) { }
    }
}
