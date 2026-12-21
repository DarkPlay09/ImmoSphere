using System.Text.RegularExpressions;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Assainissement strict côté serveur du format de texte riche (M6 / N6 / D3 / D4) :
/// neutralise tout HTML brut, script, gestionnaire d'événement (<c>on*=</c>), schéma dangereux
/// (<c>javascript:</c>, <c>vbscript:</c>, <c>data:</c>) et lien Markdown non-http(s), tout en préservant
/// la liste blanche stricte : titres (<c>##</c>, <c>###</c>), gras (<c>**…**</c>), italique (<c>*…*</c>),
/// liens <c>http(s)</c>, liens YouTube et la palette de couleurs autorisée (CGU uniquement).
/// </summary>
public static partial class RichTextSanitizer
{
    public static readonly IReadOnlySet<string> AllowedColors = new HashSet<string>(
    [
        "default",
        "primary",
        "plum",
        "navy",
        "blue",
        "teal",
        "green",
        "amber",
        "rust",
        "crimson",
    ],
    StringComparer.OrdinalIgnoreCase);

    public static string? Sanitize(string? raw, bool allowColors)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        string cleaned = raw.Replace("\r\n", "\n").Replace('\r', '\n');

        // 1. Supprime intégralement les blocs <script> et <style> avec leur contenu.
        cleaned = ScriptOrStyleBlock().Replace(cleaned, string.Empty);

        // 2. Supprime toute balise HTML résiduelle (<img ...>, <iframe ...>, <svg ...>, etc.).
        cleaned = HtmlTag().Replace(cleaned, string.Empty);

        // 3. Neutralise les liens Markdown dont l'URL n'est pas strictement http:// ou https://.
        cleaned = MarkdownLink().Replace(cleaned, match =>
        {
            string label = match.Groups[1].Value;
            string url = match.Groups[2].Value.Trim();
            return Uri.TryCreate(url, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                ? $"[{label}]({url})"
                : label;
        });

        // 4. Neutralise les schémas d'URL dangereux résiduels (javascript:, vbscript:, data:).
        cleaned = DangerousScheme().Replace(cleaned, string.Empty);

        // 5. Neutralise les attributs d'événement (onclick=, onerror=, onload=...).
        cleaned = InlineEventHandler().Replace(cleaned, string.Empty);

        // 6. Filtre les balises de couleur {color:code}...{/color} selon la liste blanche.
        cleaned = ColorSpan().Replace(cleaned, match =>
        {
            string colorCode = match.Groups[1].Value.Trim().ToLowerInvariant();
            string inner = match.Groups[2].Value;
            return allowColors && AllowedColors.Contains(colorCode)
                ? $"{{color:{colorCode}}}{inner}{{/color}}"
                : inner;
        });

        cleaned = cleaned.Trim();
        return cleaned.Length == 0 ? null : cleaned;
    }

    [GeneratedRegex(@"<(script|style)\b[^>]*>[\s\S]*?</\1>", RegexOptions.IgnoreCase)]
    private static partial Regex ScriptOrStyleBlock();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex HtmlTag();

    [GeneratedRegex(@"\[([^\]\n]+)\]\(((?:[^()\n]|\([^()\n]*\))+)\)")]
    private static partial Regex MarkdownLink();

    [GeneratedRegex(@"\b(?:javascript|vbscript|data)\s*:", RegexOptions.IgnoreCase)]
    private static partial Regex DangerousScheme();

    [GeneratedRegex(@"\bon[a-z]+\s*=", RegexOptions.IgnoreCase)]
    private static partial Regex InlineEventHandler();

    [GeneratedRegex(@"\{color:([a-zA-Z0-9_-]+)\}([\s\S]*?)\{/color\}")]
    private static partial Regex ColorSpan();
}
