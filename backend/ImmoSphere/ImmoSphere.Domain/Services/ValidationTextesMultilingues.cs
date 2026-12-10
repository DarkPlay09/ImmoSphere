using ImmoSphere.Domain.Core.Faq;
using ImmoSphere.Domain.Exceptions;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Nettoie les textes saisis dans les 4 langues (fr, en, de, nl) par l'administrateur :
/// les langues inconnues et les textes vides sont ignorés, les textes trop longs refusés.
/// </summary>
internal static class ValidationTextesMultilingues
{
    public static Dictionary<string, string> Nettoyer(IReadOnlyDictionary<string, string?>? textes, int longueurMax)
    {
        var resultat = new Dictionary<string, string>();
        if (textes is null)
        {
            return resultat;
        }

        foreach (var (langue, texte) in textes)
        {
            string code = (langue ?? string.Empty).Trim().ToLowerInvariant();
            string valeur = (texte ?? string.Empty).Trim();
            if (!LanguesFaq.Supportees.Contains(code) || valeur.Length == 0)
            {
                continue;
            }

            if (valeur.Length > longueurMax)
            {
                throw new ContenuAdminInvalideException(
                    RegleContenuAdmin.TexteTropLong,
                    $"Un texte ne peut pas dépasser {longueurMax} caractères.");
            }

            resultat[code] = valeur;
        }

        return resultat;
    }
}
