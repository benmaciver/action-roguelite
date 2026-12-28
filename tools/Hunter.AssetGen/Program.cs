using System.Globalization;
using Hunter.AssetGen.Export;
using Hunter.AssetGen.Preview;

namespace Hunter.AssetGen;

public static class Program
{
    public sealed record CliOptions(float? ScaleOverride, string? OutDir, string? RecipePath, int Port);

    public static int Main(string[] args) => Run(args);

    public static int Run(string[] args)
    {
        if (args.Length == 0)
        {
            PrintUsage();
            return 1;
        }

        var command = args[0].ToLowerInvariant();
        return command switch
        {
            "export" => RunExport(args),
            "preview" => RunPreview(args),
            _ => UnknownCommand(args[0])
        };
    }

    sealed class OptionAccumulator
    {
        public float? ScaleOverride;
        public string? OutDir;
        public string? RecipePath;
        public int Port = 5173;
    }

    public static bool TryParseOptions(string[] args, bool allowPort, out CliOptions options)
    {
        var state = new OptionAccumulator();
        for (var i = 1; i < args.Length; i++)
        {
            if (!ApplyOption(args, ref i, allowPort, state))
            {
                options = default!;
                return false;
            }
        }

        options = new CliOptions(state.ScaleOverride, state.OutDir, state.RecipePath, state.Port);
        return true;
    }

    static bool ApplyOption(string[] args, ref int index, bool allowPort, OptionAccumulator state)
    {
        var flag = args[index];
        return flag switch
        {
            "--scale" => TryParseScale(args, ref index, out state.ScaleOverride),
            "--out" => TryConsumeValue(args, ref index, "--out", out state.OutDir),
            "--recipe" => TryConsumeValue(args, ref index, "--recipe", out state.RecipePath),
            "--port" when allowPort => TryParsePort(args, ref index, out state.Port),
            _ => UnknownOption(flag)
        };
    }

    static bool TryConsumeValue(string[] args, ref int index, string optionName, out string? value)
    {
        if (index + 1 >= args.Length)
        {
            Console.Error.WriteLine($"Missing value for {optionName}.");
            value = null;
            return false;
        }

        value = args[++index];
        return true;
    }

    static bool TryParseScale(string[] args, ref int index, out float? scaleOverride)
    {
        if (index + 1 >= args.Length || !float.TryParse(args[++index], CultureInfo.InvariantCulture, out var parsed) || parsed <= 0f)
        {
            Console.Error.WriteLine("Invalid or missing value for --scale.");
            scaleOverride = null;
            return false;
        }

        scaleOverride = parsed;
        return true;
    }

    static bool TryParsePort(string[] args, ref int index, out int port)
    {
        if (index + 1 >= args.Length || !int.TryParse(args[++index], CultureInfo.InvariantCulture, out var parsed) || parsed < 0 || parsed > 65535)
        {
            Console.Error.WriteLine("Invalid or missing value for --port.");
            port = 0;
            return false;
        }

        port = parsed;
        return true;
    }

    static bool UnknownOption(string flag)
    {
        Console.Error.WriteLine($"Unknown option '{flag}'.");
        PrintUsage();
        return false;
    }

    static int UnknownCommand(string command)
    {
        Console.Error.WriteLine($"Unknown command '{command}'.");
        PrintUsage();
        return 1;
    }

    static int RunExport(string[] args)
    {
        if (!TryParseOptions(args, allowPort: false, out var options))
        {
            return 1;
        }

        var recipePath = options.RecipePath ?? ResolveDefaultRecipePath();
        var outDir = options.OutDir ?? ResolveDefaultOutDir();

        var result = AssetExporter.Export(recipePath, outDir, options.ScaleOverride);
        Console.WriteLine($"Exported {result.PngPath} and {result.JsonPath} (drawScale={result.Metadata.DrawScale}).");
        return 0;
    }

    static int RunPreview(string[] args)
    {
        if (!TryParseOptions(args, allowPort: true, out var options))
        {
            return 1;
        }

        var recipePath = options.RecipePath ?? ResolveDefaultRecipePath();

        using var server = PreviewServer.Start(recipePath, options.ScaleOverride, options.Port);
        Console.WriteLine($"Preview server listening at {server.BaseUri} (watching {Path.GetFullPath(recipePath)}). Press Ctrl+C to stop.");

        using var stopSignal = new ManualResetEventSlim(false);
        ConsoleCancelEventHandler handler = (_, e) =>
        {
            e.Cancel = true;
            stopSignal.Set();
        };
        Console.CancelKeyPress += handler;
        try
        {
            stopSignal.Wait();
        }
        finally
        {
            Console.CancelKeyPress -= handler;
        }

        return 0;
    }

    static string ResolveDefaultRecipePath()
    {
        var cwdRecipe = Path.Combine(Directory.GetCurrentDirectory(), "tools", "Hunter.AssetGen", "recipes.json");
        if (File.Exists(cwdRecipe)) return cwdRecipe;

        var localRecipe = Path.Combine(AppContext.BaseDirectory, "recipes.json");
        if (File.Exists(localRecipe)) return localRecipe;

        return Path.Combine(Directory.GetCurrentDirectory(), "recipes.json");
    }

    static string ResolveDefaultOutDir()
    {
        var repoAssets = Path.Combine(Directory.GetCurrentDirectory(), "src", "Hunter.Game", "Assets");
        if (Directory.Exists(Path.Combine(Directory.GetCurrentDirectory(), "src", "Hunter.Game")))
        {
            return repoAssets;
        }
        return Path.Combine(Directory.GetCurrentDirectory(), "Assets");
    }

    static void PrintUsage()
    {
        Console.WriteLine("Usage:");
        Console.WriteLine("  Hunter.AssetGen export [--scale <worldUnitsPerPixel>] [--out <dir>] [--recipe <path>]");
        Console.WriteLine("  Hunter.AssetGen preview [--scale <worldUnitsPerPixel>] [--out <dir>] [--recipe <path>] [--port <port>]");
    }
}
