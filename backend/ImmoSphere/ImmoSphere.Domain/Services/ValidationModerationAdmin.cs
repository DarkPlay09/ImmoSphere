using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Exceptions;

namespace ImmoSphere.Domain.Services;

/// <summary>Validation commune des paramètres de recherche, pagination et motifs de modération.</summary>
internal static class ValidationModerationAdmin
{
    public static string? NormaliserRecherche(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte))
        {
            return null;
        }

        string nettoye = texte.Trim();
        if (nettoye.Length > ReglesModerationAdmin.LongueurMaxRecherche)
        {
            throw new RechercheAdminInvalideException(
                RegleRechercheAdmin.TexteTropLong,
                $"La recherche ne peut pas dépasser {ReglesModerationAdmin.LongueurMaxRecherche} caractères.");
        }

        return nettoye;
    }

    public static void ValiderPagination(int page, int taillePage)
    {
        if (page < 1)
        {
            throw new RechercheAdminInvalideException(
                RegleRechercheAdmin.PageInvalide,
                "Le numéro de page doit être supérieur ou égal à 1.");
        }

        if (taillePage < 1 || taillePage > ReglesModerationAdmin.TaillePageMax)
        {
            throw new RechercheAdminInvalideException(
                RegleRechercheAdmin.TaillePageInvalide,
                $"La taille de page doit être comprise entre 1 et {ReglesModerationAdmin.TaillePageMax}.");
        }
    }

    public static string ValiderMotifObligatoire(string? motif, RegleModerationInvalide regleObligatoire)
    {
        string nettoye = (motif ?? string.Empty).Trim();
        if (nettoye.Length == 0)
        {
            throw new ModerationValidationException(
                regleObligatoire,
                "Un motif ou message obligatoire doit être renseigné.");
        }

        if (nettoye.Length > ReglesModerationAdmin.LongueurMaxMotif)
        {
            throw new ModerationValidationException(
                RegleModerationInvalide.TexteTropLong,
                $"Le texte ne peut pas dépasser {ReglesModerationAdmin.LongueurMaxMotif} caractères.");
        }

        return nettoye;
    }
}
