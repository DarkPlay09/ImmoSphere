namespace ImmoSphere.Domain.Core;

/// <summary>
/// Codes de langue pris en charge par la plateforme (fr, en, de, nl).
/// Toute langue absente ou inconnue se replie sur le français.
/// </summary>
public static class SupportedLanguages
{
    public const string Francais = "fr";
    public const string Anglais = "en";
    public const string Allemand = "de";
    public const string Neerlandais = "nl";
    public const string ParDefaut = Francais;

    public static readonly IReadOnlyList<string> Supportees = [Francais, Anglais, Allemand, Neerlandais];

    public static string? NormalizePreference(string? value)
    {
        var code = value?.Trim().ToLowerInvariant();
        return code != null && Supportees.Contains(code) ? code : null;
    }

    private static readonly char[] SeparateursLangue = ['-', '_'];

    /// <summary>
    /// Extrait la première langue supportée depuis un code court (<c>en</c>, <c>nl-BE</c>) ou
    /// un en-tête HTTP <c>Accept-Language</c> (<c>de-DE,de;q=0.9,en;q=0.8</c>).
    /// </summary>
    public static string Normaliser(string? langue)
    {
        if (string.IsNullOrWhiteSpace(langue))
        {
            return ParDefaut;
        }

        foreach (string segment in langue.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            string code = ExtraireCodePrincipal(segment);
            if (Supportees.Contains(code))
            {
                return code;
            }
        }

        return ParDefaut;
    }

    private static string ExtraireCodePrincipal(string segment)
    {
        string sansPoids = segment.Split(';', 2)[0].Trim();
        int separateur = sansPoids.IndexOfAny(SeparateursLangue);
        string principal = separateur >= 0 ? sansPoids[..separateur] : sansPoids;
        return principal.ToLowerInvariant();
    }
}
