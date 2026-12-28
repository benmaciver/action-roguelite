using System.Globalization;
using Hunter.AssetGen.Export;

namespace Hunter.AssetGen;

public static class Program
{
    public static int Main(string[] args) => Run(args);

    public static int Run(string[] args)
    {
        if (args.Length == 0)
        {
            PrintUsage();
            return 1;
        }

        var command = args[0].ToLowerInvariant();
        if (command != "export")
        {
            Console.Error.WriteLine($"Unknown command '{args[0]}'.");
            PrintUsage();
            return 1;
        }

        float? scaleOverride = null;
        string? outDir = null;
        string? recipePath = null;

        for (var i = 1; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--scale":
                    if (i + 1 >= args.Length || !float.TryParse(args[++i], CultureInfo.InvariantCulture, out var parsedScale))
                    {
                        Console.Error.WriteLine("Invalid or missing value for --scale.");
                        return 1;
                    }
                    scaleOverride = parsedScale;
                    break;
                case "--out":
                    if (i + 1 >= args.Length)
                    {
                        Console.Error.WriteLine("Missing value for --out.");
                        return 1;
                    }
                    outDir = args[++i];
                    break;
                case "--recipe":
                    if (i + 1 >= args.Length)
                    {
                        Console.Error.WriteLine("Missing value for --recipe.");
                        return 1;
                    }
                    recipePath = args[++i];
                    break;
                default:
                    Console.Error.WriteLine($"Unknown option '{args[i]}'.");
                    PrintUsage();
                    return 1;
            }
        }

        recipePath ??= ResolveDefaultRecipePath();
        outDir ??= ResolveDefaultOutDir();

        var result = AssetExporter.Export(recipePath, outDir, scaleOverride);
        Console.WriteLine($"Exported {result.PngPath} and {result.JsonPath} (drawScale={result.Metadata.DrawScale}).");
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
        Console.WriteLine("Usage: Hunter.AssetGen export [--scale <worldUnitsPerPixel>] [--out <dir>] [--recipe <path>]");
    }
}
