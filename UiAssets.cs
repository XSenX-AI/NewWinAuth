using System.Reflection;

namespace NewAuth;

internal static class UiAssets
{
    private static readonly Assembly Assembly = typeof(UiAssets).Assembly;
    private static readonly Dictionary<string, Image> Images = new(StringComparer.OrdinalIgnoreCase);

    public static Image Image(string fileName)
    {
        if (Images.TryGetValue(fileName, out Image? image))
        {
            return image;
        }

        using Stream stream = fileName.StartsWith("base64:", StringComparison.OrdinalIgnoreCase)
            ? new MemoryStream(Convert.FromBase64String(fileName[7..]))
            : Open(fileName);
        using System.Drawing.Image source = System.Drawing.Image.FromStream(stream);
        image = new Bitmap(source);
        Images[fileName] = image;
        return image;
    }

    public static Icon Icon(string fileName)
    {
        using Stream stream = Open(fileName);
        return new Icon(stream);
    }

    private static Stream Open(string fileName)
    {
        string suffix = $".Assets.{fileName}";
        string? resourceName = Assembly.GetManifestResourceNames().FirstOrDefault(name => name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
        return resourceName is null
            ? throw new InvalidOperationException($"Embedded UI asset not found: {fileName}")
            : Assembly.GetManifestResourceStream(resourceName)!;
    }
}
