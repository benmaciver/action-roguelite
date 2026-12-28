using System.Text.Json;
using Hunter.Sim;
using Xunit;

namespace Hunter.Tests;

public class HunterSheetMetadataTests
{
    const int SheetWidth = 256;
    const int SheetHeight = 128;

    static HunterSpriteSheetMetadata CreateValidMetadata()
    {
        var idle = new List<SpriteFrameRect>
        {
            new(1, 1, 24, 42),
            new(26, 1, 24, 42)
        };
        var run = new List<SpriteFrameRect>
        {
            new(51, 1, 24, 42),
            new(76, 1, 24, 42),
            new(101, 1, 24, 42),
            new(126, 1, 24, 42),
            new(151, 1, 24, 42),
            new(176, 1, 24, 42)
        };
        var jump = new List<SpriteFrameRect> { new(201, 1, 24, 42) };
        var fall = new List<SpriteFrameRect> { new(226, 1, 24, 42) };

        var animations = new Dictionary<string, List<SpriteFrameRect>>
        {
            ["idle"] = idle,
            ["run"] = run,
            ["jump"] = jump,
            ["fall"] = fall
        };

        var hunter = new HunterAssetMetadata(
            FrameWidth: 24,
            FrameHeight: 42,
            ShoulderPivot: new SpritePivotPoint(12f, 15f),
            Animations: animations,
            AimArm: new AimArmAssetMetadata(
                Frame: new SpriteFrameRect(1, 44, 10, 6),
                Pivot: new SpritePivotPoint(2f, 3f)));

        var weapons = new Dictionary<string, WeaponAssetMetadata>();
        var x = 12;
        foreach (var kind in Enum.GetValues<WeaponKind>())
        {
            weapons[kind.ToString()] = new WeaponAssetMetadata(
                Frame: new SpriteFrameRect(x, 44, 20, 9),
                Pivot: new SpritePivotPoint(4f, 5f),
                MuzzlePoint: new SpritePivotPoint(19f, 4f));
            x += 22;
        }

        var muzzleFlash = new MuzzleFlashAssetMetadata(
            Frames:
            [
                new SpriteFrameRect(1, 60, 12, 10),
                new SpriteFrameRect(14, 60, 12, 10)
            ],
            Pivot: new SpritePivotPoint(0f, 5f));

        return new HunterSpriteSheetMetadata(
            DrawScale: 2f,
            Hunter: hunter,
            Weapons: weapons,
            MuzzleFlash: muzzleFlash);
    }

    static string Serialize(HunterSpriteSheetMetadata metadata) =>
        JsonSerializer.Serialize(metadata, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

    [Fact]
    public void ParseAndValidate_ValidJson_ReturnsMetadata()
    {
        var json = Serialize(CreateValidMetadata());

        var parsed = HunterSheetMetadata.ParseAndValidate(json, SheetWidth, SheetHeight, "hunter-sheet.json");

        Assert.Equal(2f, parsed.DrawScale);
        Assert.Equal(24, parsed.Hunter.FrameWidth);
        Assert.Equal(42, parsed.Hunter.FrameHeight);
        Assert.Equal(HunterSpritePose.IdleFrameCount, parsed.Hunter.Animations["idle"].Count);
        Assert.Equal(HunterSpritePose.RunFrameCount, parsed.Hunter.Animations["run"].Count);
        Assert.Equal(Enum.GetValues<WeaponKind>().Length, parsed.Weapons.Count);
        Assert.Equal(2, parsed.MuzzleFlash.Frames.Count);
    }

    [Fact]
    public void ParseAndValidate_NullJsonLiteral_ThrowsInvalidDataException()
    {
        Assert.Throws<InvalidDataException>(() =>
            HunterSheetMetadata.ParseAndValidate("null", SheetWidth, SheetHeight, "hunter-sheet.json"));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    public void Validate_InvalidDrawScale_ThrowsInvalidDataException(float drawScale)
    {
        var metadata = CreateValidMetadata() with { DrawScale = drawScale };

        Assert.Throws<InvalidDataException>(() =>
            HunterSheetMetadata.Validate(metadata, SheetWidth, SheetHeight, "hunter-sheet.json"));
    }

    [Fact]
    public void Validate_MissingHunter_ThrowsInvalidDataException()
    {
        var metadata = CreateValidMetadata() with { Hunter = null! };

        Assert.Throws<InvalidDataException>(() =>
            HunterSheetMetadata.Validate(metadata, SheetWidth, SheetHeight, "hunter-sheet.json"));
    }

    [Theory]
    [InlineData(0, 42)]
    [InlineData(24, 0)]
    public void Validate_InvalidHunterDimensions_ThrowsInvalidDataException(int width, int height)
    {
        var valid = CreateValidMetadata();
        var metadata = valid with { Hunter = valid.Hunter with { FrameWidth = width, FrameHeight = height } };

        Assert.Throws<InvalidDataException>(() =>
            HunterSheetMetadata.Validate(metadata, SheetWidth, SheetHeight, "hunter-sheet.json"));
    }

    [Fact]
    public void Validate_MissingShoulderPivot_ThrowsInvalidDataException()
    {
        var valid = CreateValidMetadata();
        var metadata = valid with { Hunter = valid.Hunter with { ShoulderPivot = null! } };

        Assert.Throws<InvalidDataException>(() =>
            HunterSheetMetadata.Validate(metadata, SheetWidth, SheetHeight, "hunter-sheet.json"));
    }

    [Fact]
    public void Validate_MissingAnimations_ThrowsInvalidDataException()
    {
        var valid = CreateValidMetadata();
        var metadata = valid with { Hunter = valid.Hunter with { Animations = null! } };

        Assert.Throws<InvalidDataException>(() =>
            HunterSheetMetadata.Validate(metadata, SheetWidth, SheetHeight, "hunter-sheet.json"));
    }

    [Theory]
    [InlineData("idle")]
    [InlineData("run")]
    [InlineData("jump")]
    [InlineData("fall")]
    public void Validate_MissingRequiredAnimationTag_ThrowsInvalidDataException(string missingTag)
    {
        var valid = CreateValidMetadata();
        valid.Hunter.Animations.Remove(missingTag);

        Assert.Throws<InvalidDataException>(() =>
            HunterSheetMetadata.Validate(valid, SheetWidth, SheetHeight, "hunter-sheet.json"));
    }

    [Fact]
    public void Validate_WrongAnimationFrameCount_ThrowsInvalidDataException()
    {
        var valid = CreateValidMetadata();
        valid.Hunter.Animations["idle"].RemoveAt(1);

        Assert.Throws<InvalidDataException>(() =>
            HunterSheetMetadata.Validate(valid, SheetWidth, SheetHeight, "hunter-sheet.json"));
    }

    [Fact]
    public void Validate_MissingAimArmOrPivot_ThrowsInvalidDataException()
    {
        var valid = CreateValidMetadata();
        var missingAimArm = valid with { Hunter = valid.Hunter with { AimArm = null! } };
        var missingPivot = valid with { Hunter = valid.Hunter with { AimArm = valid.Hunter.AimArm with { Pivot = null! } } };

        Assert.Throws<InvalidDataException>(() =>
            HunterSheetMetadata.Validate(missingAimArm, SheetWidth, SheetHeight, "hunter-sheet.json"));
        Assert.Throws<InvalidDataException>(() =>
            HunterSheetMetadata.Validate(missingPivot, SheetWidth, SheetHeight, "hunter-sheet.json"));
    }

    [Fact]
    public void Validate_MissingWeaponsOrWeaponEntry_ThrowsInvalidDataException()
    {
        var valid = CreateValidMetadata();
        var missingWeapons = valid with { Weapons = null! };
        Assert.Throws<InvalidDataException>(() =>
            HunterSheetMetadata.Validate(missingWeapons, SheetWidth, SheetHeight, "hunter-sheet.json"));

        var missingEntry = CreateValidMetadata();
        missingEntry.Weapons.Remove(WeaponKind.Shotgun.ToString());
        Assert.Throws<InvalidDataException>(() =>
            HunterSheetMetadata.Validate(missingEntry, SheetWidth, SheetHeight, "hunter-sheet.json"));
    }

    [Fact]
    public void Validate_WeaponMissingPivotOrMuzzlePoint_ThrowsInvalidDataException()
    {
        var missingPivot = CreateValidMetadata();
        missingPivot.Weapons[WeaponKind.PulseRifle.ToString()] =
            missingPivot.Weapons[WeaponKind.PulseRifle.ToString()] with { Pivot = null! };
        Assert.Throws<InvalidDataException>(() =>
            HunterSheetMetadata.Validate(missingPivot, SheetWidth, SheetHeight, "hunter-sheet.json"));

        var missingMuzzle = CreateValidMetadata();
        missingMuzzle.Weapons[WeaponKind.PulseRifle.ToString()] =
            missingMuzzle.Weapons[WeaponKind.PulseRifle.ToString()] with { MuzzlePoint = null! };
        Assert.Throws<InvalidDataException>(() =>
            HunterSheetMetadata.Validate(missingMuzzle, SheetWidth, SheetHeight, "hunter-sheet.json"));
    }

    [Fact]
    public void Validate_InvalidMuzzleFlash_ThrowsInvalidDataException()
    {
        var valid = CreateValidMetadata();

        Assert.Throws<InvalidDataException>(() =>
            HunterSheetMetadata.Validate(valid with { MuzzleFlash = null! }, SheetWidth, SheetHeight, "hunter-sheet.json"));

        Assert.Throws<InvalidDataException>(() =>
            HunterSheetMetadata.Validate(
                valid with { MuzzleFlash = valid.MuzzleFlash with { Frames = null! } },
                SheetWidth,
                SheetHeight,
                "hunter-sheet.json"));

        Assert.Throws<InvalidDataException>(() =>
            HunterSheetMetadata.Validate(
                valid with { MuzzleFlash = valid.MuzzleFlash with { Frames = [] } },
                SheetWidth,
                SheetHeight,
                "hunter-sheet.json"));

        Assert.Throws<InvalidDataException>(() =>
            HunterSheetMetadata.Validate(
                valid with { MuzzleFlash = valid.MuzzleFlash with { Pivot = null! } },
                SheetWidth,
                SheetHeight,
                "hunter-sheet.json"));
    }

    [Theory]
    [InlineData(0, 0, 0, 10)]
    [InlineData(0, 0, 10, 0)]
    [InlineData(-1, 0, 10, 10)]
    [InlineData(0, -1, 10, 10)]
    [InlineData(SheetWidth - 5, 0, 10, 10)]
    [InlineData(0, SheetHeight - 5, 10, 10)]
    public void Validate_FrameInvalidOrOutOfBounds_ThrowsInvalidDataException(int x, int y, int width, int height)
    {
        var valid = CreateValidMetadata();
        valid.Hunter.Animations["jump"][0] = new SpriteFrameRect(x, y, width, height);

        Assert.Throws<InvalidDataException>(() =>
            HunterSheetMetadata.Validate(valid, SheetWidth, SheetHeight, "hunter-sheet.json"));
    }

    [Fact]
    public void Validate_NullFrame_ThrowsInvalidDataException()
    {
        var valid = CreateValidMetadata();
        valid.MuzzleFlash.Frames[0] = null!;

        Assert.Throws<InvalidDataException>(() =>
            HunterSheetMetadata.Validate(valid, SheetWidth, SheetHeight, "hunter-sheet.json"));
    }
}
