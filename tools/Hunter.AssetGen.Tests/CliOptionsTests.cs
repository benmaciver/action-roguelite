namespace Hunter.AssetGen.Tests;

public class CliOptionsTests
{
    [Fact]
    public void TryParseOptions_ParsesRecipeAndPortWhenAllowed()
    {
        var ok = Program.TryParseOptions(
            ["preview", "--recipe", "custom/recipes.json", "--port", "8080", "--scale", "1.5", "--out", "dist"],
            allowPort: true,
            out var options);

        Assert.True(ok);
        Assert.Equal("custom/recipes.json", options.RecipePath);
        Assert.Equal(8080, options.Port);
        Assert.Equal(1.5f, options.ScaleOverride);
        Assert.Equal("dist", options.OutDir);
    }

    [Fact]
    public void TryParseOptions_RejectsPortWhenNotAllowed()
    {
        var ok = Program.TryParseOptions(["export", "--port", "8080"], allowPort: false, out _);

        Assert.False(ok);
    }

    [Theory]
    [InlineData("--scale")]
    [InlineData("--out")]
    [InlineData("--recipe")]
    [InlineData("--port")]
    public void TryParseOptions_RejectsMissingOptionValues(string flag)
    {
        var ok = Program.TryParseOptions(["preview", flag], allowPort: true, out _);

        Assert.False(ok);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-2")]
    [InlineData("not-a-number")]
    public void TryParseOptions_RejectsInvalidScale(string value)
    {
        var ok = Program.TryParseOptions(["export", "--scale", value], allowPort: false, out _);

        Assert.False(ok);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("65536")]
    [InlineData("abc")]
    public void TryParseOptions_RejectsInvalidPort(string value)
    {
        var ok = Program.TryParseOptions(["preview", "--port", value], allowPort: true, out _);

        Assert.False(ok);
    }

    [Fact]
    public void TryParseOptions_RejectsUnknownFlags()
    {
        var ok = Program.TryParseOptions(["export", "--unknown"], allowPort: false, out _);

        Assert.False(ok);
    }
}
