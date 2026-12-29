using System.Text.Json;
using Hunter.AssetGen.Export;

namespace Hunter.AssetGen.Recipes;

public sealed class ArmRecipe
{
    public string Path { get; init; } = string.Empty;
    public PivotPoint Pivot { get; init; } = new(0f, 0f);
}

public sealed class HunterRecipe
{
    public PivotPoint ShoulderPivot { get; init; } = new(17f, 15f);
    public Dictionary<string, List<string>> Animations { get; init; } = new();
    public ArmRecipe BackArm { get; init; } = new();
    public ArmRecipe FrontArm { get; init; } = new();
}

public sealed class WeaponRecipe
{
    public string Path { get; init; } = string.Empty;
    public PivotPoint Pivot { get; init; } = new(8f, 4f);
    public PivotPoint MuzzlePoint { get; init; } = new(31f, 3f);
}

public sealed class MuzzleFlashRecipe
{
    public List<string> Frames { get; init; } = [];
    public PivotPoint Pivot { get; init; } = new(0.5f, 3.5f);
}

public sealed class RecipeConfig
{
    static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public float DrawScale { get; init; } = 1.7f;
    public HunterRecipe Hunter { get; init; } = new();
    public Dictionary<string, WeaponRecipe> Weapons { get; init; } = new();
    public MuzzleFlashRecipe MuzzleFlash { get; init; } = new();

    public static RecipeConfig Load(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<RecipeConfig>(json, JsonOptions)
            ?? throw new InvalidDataException($"Failed to deserialize recipe config from '{path}'.");
    }
}
