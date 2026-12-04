namespace ImmoSphere.Domain.Services;

/// <summary>
/// Reconnaît une image raster (JPEG, PNG, WebP) à partir de son type déclaré ET de sa signature binaire.
/// Le SVG n'est jamais accepté (il peut contenir du script).
/// </summary>
public static class ImageRaster
{
    private static readonly byte[] SignaturePng = [137, 80, 78, 71, 13, 10, 26, 10];

    /// <returns>L'extension du fichier (".jpg", ".png", ".webp") ou <c>null</c> si le contenu n'est pas reconnu.</returns>
    public static string? DetecterExtension(ReadOnlySpan<byte> contenu, string contentType)
    {
        if (EstType(contentType, "image/jpeg") && contenu.Length >= 3
            && contenu[0] == 0xFF && contenu[1] == 0xD8 && contenu[2] == 0xFF)
        {
            return ".jpg";
        }

        if (EstType(contentType, "image/png") && contenu.Length >= SignaturePng.Length
            && contenu[..SignaturePng.Length].SequenceEqual(SignaturePng))
        {
            return ".png";
        }

        if (EstType(contentType, "image/webp") && contenu.Length >= 12
            && contenu[..4].SequenceEqual("RIFF"u8) && contenu.Slice(8, 4).SequenceEqual("WEBP"u8))
        {
            return ".webp";
        }

        return null;
    }

    private static bool EstType(string? contentType, string attendu) =>
        string.Equals(contentType, attendu, StringComparison.OrdinalIgnoreCase);
}
