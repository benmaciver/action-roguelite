namespace Hunter.AssetGen.Preview;

public static class PreviewHtml
{
    const string ResourceName = "Hunter.AssetGen.Preview.preview.html";

    public static string Document { get; } = LoadDocument();

    static string LoadDocument()
    {
        var assembly = typeof(PreviewHtml).Assembly;
        using var stream = assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{ResourceName}' was not found.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
