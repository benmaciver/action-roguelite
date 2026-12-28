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

    public static bool TryParseOptions(string[] args, bool allowPort, out CliOptions options)
    {
        float? scaleOverride = null;
        string? outDir = null;
        string? recipePath = null;
        var port = 5173;

        for (var i = 1; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--scale":
                    if (i + 1 >= args.Length || !float.TryParse(args[++i], CultureInfo.InvariantCulture, out var parsedScale) || parsedScale <= 0f)
                    {
                        Console.Error.WriteLine("Invalid or missing value for --scale.");
                        options = default!;
                        return false;
                    }
                    scaleOverride = parsedScale;
                    break;
                case "--out":
                    if (i + 1 >= args.Length)
                    {
                        Console.Error.WriteLine("Missing value for --out.");
                        options = default!;
                        return false;
                    }
                    outDir = args[++i];
                    break;
                case "--recipe":
                    if (i + 1 >= args.Length)
                    {
                        Console.Error.WriteLine("Missing value for --recipe.");
                        options = default!;
                        return false;
                    }
                    recipePath = args[++i];
                    break;
                case "--port" when allowPort:
                    if (i + 1 >= args.Length || !int.TryParse(args[++i], CultureInfo.InvariantCulture, out var parsedPort) || parsedPort < 0 || parsedPort > 65535)
                    {
                        Console.Error.WriteLine("Invalid or missing value for --port.");
                        options = default!;
                        return false;
                    }
                    port = parsedPort;
                    break;
                default:
                    Console.Error.WriteLine($"Unknown option '{args[i]}'.");
                    PrintUsage();
                    options = default!;
                    return false;
            }
        }

        options = new CliOptions(scaleOverride, outDir, recipePath, port);
        return true;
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
