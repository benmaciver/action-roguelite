using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Hunter.AssetGen.Export;
using Hunter.AssetGen.Imaging;
using Hunter.AssetGen.Preview;

namespace Hunter.AssetGen.Tests;

public class PreviewServerTests
{
    static string FindRecipePath()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "recipes.json");
        if (File.Exists(path)) return path;
        throw new FileNotFoundException("recipes.json not found in test output directory.", path);
    }

    [Fact]
    public async Task PreviewServer_ServesHtmlSheetPngAndMetadataContract()
    {
        await using var server = PreviewServer.Start(FindRecipePath(), scaleOverride: 1f, port: 0);
        using var client = new HttpClient { BaseAddress = server.BaseUri };

        var htmlResp = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, htmlResp.StatusCode);
        Assert.Equal("text/html", htmlResp.Content.Headers.ContentType?.MediaType);
        var html = await htmlResp.Content.ReadAsStringAsync();

        Assert.Contains("idle", html);
        Assert.Contains("run", html);
        Assert.Contains("jump", html);
        Assert.Contains("fall", html);
        Assert.Contains("aim", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("grid", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("zoom", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("background", html, StringComparison.OrdinalIgnoreCase);

        var pngResp = await client.GetAsync("/sheet.png");
        Assert.Equal(HttpStatusCode.OK, pngResp.StatusCode);
        Assert.Equal("image/png", pngResp.Content.Headers.ContentType?.MediaType);
        var pngBytes = await pngResp.Content.ReadAsByteArrayAsync();
        var decodedSheet = PngCodec.Decode(pngBytes);
        Assert.True(decodedSheet.Width > 0 && decodedSheet.Height > 0);

        var jsonResp = await client.GetAsync("/sheet.json");
        Assert.Equal(HttpStatusCode.OK, jsonResp.StatusCode);
        Assert.Equal("application/json", jsonResp.Content.Headers.ContentType?.MediaType);
        var jsonText = await jsonResp.Content.ReadAsStringAsync();
        var metadata = JsonSerializer.Deserialize<SpriteSheetMetadata>(jsonText, SpriteSheetMetadata.JsonOptions)!;
        Assert.Equal(1f, metadata.DrawScale);
        Assert.Equal(34, metadata.Hunter.FrameWidth);
        Assert.Equal(54, metadata.Hunter.FrameHeight);

        var notFoundResp = await client.GetAsync("/nonexistent");
        Assert.Equal(HttpStatusCode.NotFound, notFoundResp.StatusCode);
    }

    [Fact]
    public async Task PreviewServer_ReloadsRenderedSpritesWhenRecipeFileChanges()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "hunter-preview-reload-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        var tempRecipe = Path.Combine(tempDir, "recipes.json");
        File.Copy(FindRecipePath(), tempRecipe);
        var sourceAssetsLink = Path.Combine(tempDir, "SourceAssets");
        var realSourceAssets = Path.Combine(Path.GetDirectoryName(FindRecipePath())!, "SourceAssets");
        Directory.CreateSymbolicLink(sourceAssetsLink, realSourceAssets);

        try
        {
            await using var server = PreviewServer.Start(tempRecipe, scaleOverride: null, port: 0);
            using var client = new HttpClient { BaseAddress = server.BaseUri };

            var v1 = await GetVersionAsync(client);
            Assert.Equal(1, v1.Version);
            Assert.Null(v1.Error);

            var initialMeta = await GetMetadataAsync(client);
            Assert.Equal(1.7f, initialMeta.DrawScale);
            Assert.Equal(34, initialMeta.Hunter.FrameWidth);

            // Modify drawScale from 1.7 to 2.5
            var updatedJson = (await File.ReadAllTextAsync(tempRecipe))
                .Replace("\"drawScale\": 1.7", "\"drawScale\": 2.5");
            await File.WriteAllTextAsync(tempRecipe, updatedJson);

            var v2 = await WaitForVersionAsync(client, minVersion: 2);
            Assert.True(v2.Version >= 2);
            Assert.Null(v2.Error);

            var updatedMeta = await GetMetadataAsync(client);
            Assert.Equal(2.5f, updatedMeta.DrawScale);
            Assert.Equal(34, updatedMeta.Hunter.FrameWidth);
            Assert.Equal(54, updatedMeta.Hunter.FrameHeight);

            var pngBytes = await client.GetByteArrayAsync("/sheet.png");
            var decoded = PngCodec.Decode(pngBytes);
            Assert.True(decoded.Width > 0 && decoded.Height > 0);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task PreviewServer_ReportsRecipeErrorAndRecoversOnValidSave()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "hunter-preview-err-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        var tempRecipe = Path.Combine(tempDir, "recipes.json");
        File.Copy(FindRecipePath(), tempRecipe);
        var sourceAssetsLink = Path.Combine(tempDir, "SourceAssets");
        var realSourceAssets = Path.Combine(Path.GetDirectoryName(FindRecipePath())!, "SourceAssets");
        Directory.CreateSymbolicLink(sourceAssetsLink, realSourceAssets);

        try
        {
            await using var server = PreviewServer.Start(tempRecipe, scaleOverride: null, port: 0);
            using var client = new HttpClient { BaseAddress = server.BaseUri };

            var validJson = await File.ReadAllTextAsync(tempRecipe);
            await File.WriteAllTextAsync(tempRecipe, "{ invalid json");

            var errState = await client.GetFromJsonAsync<VersionPayload>("/api/version");
            Assert.NotNull(errState);
            Assert.NotNull(errState!.Error);

            // Last valid PNG remains available
            var pngResp = await client.GetAsync("/sheet.png");
            Assert.Equal(HttpStatusCode.OK, pngResp.StatusCode);

            // Restore valid JSON
            await File.WriteAllTextAsync(tempRecipe, validJson.Replace("\"drawScale\": 1.7", "\"drawScale\": 2.0"));
            var recovered = await WaitForVersionAsync(client, minVersion: 2);
            Assert.Null(recovered.Error);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }

    [Theory]
    [InlineData("preview", "--port", "not-a-number")]
    [InlineData("preview", "--port", "70000")]
    [InlineData("preview", "--scale", "abc")]
    [InlineData("preview", "--scale", "0")]
    [InlineData("preview", "--scale", "-2")]
    [InlineData("preview", "--unknown")]
    [InlineData("export", "--scale", "0")]
    [InlineData("export", "--scale", "-1")]
    [InlineData("export", "--port", "5173")]
    public void Cli_RejectsInvalidArguments(params string[] args)
    {
        var exitCode = Program.Run(args);
        Assert.Equal(1, exitCode);
    }

    [Fact]
    public void Cli_PreviewOptions_AcceptsOutAlongsidePortScaleAndRecipe()
    {
        var ok = Program.TryParseOptions(
            ["preview", "--scale", "2", "--out", "/tmp/assets", "--recipe", "custom.json", "--port", "5174"],
            allowPort: true,
            out var options);

        Assert.True(ok);
        Assert.Equal(2f, options.ScaleOverride);
        Assert.Equal("/tmp/assets", options.OutDir);
        Assert.Equal("custom.json", options.RecipePath);
        Assert.Equal(5174, options.Port);
    }

    static async Task<VersionPayload> GetVersionAsync(HttpClient client)
    {
        var payload = await client.GetFromJsonAsync<VersionPayload>("/api/version");
        Assert.NotNull(payload);
        return payload!;
    }

    static async Task<VersionPayload> WaitForVersionAsync(HttpClient client, long minVersion)
    {
        var deadline = DateTime.UtcNow.AddSeconds(3);
        while (DateTime.UtcNow < deadline)
        {
            var payload = await GetVersionAsync(client);
            if (payload.Version >= minVersion) return payload;
            await Task.Delay(50);
        }
        return await GetVersionAsync(client);
    }

    static async Task<SpriteSheetMetadata> GetMetadataAsync(HttpClient client)
    {
        var json = await client.GetStringAsync("/sheet.json");
        return JsonSerializer.Deserialize<SpriteSheetMetadata>(json, SpriteSheetMetadata.JsonOptions)!;
    }

    sealed record VersionPayload(long Version, string? Error);
}
