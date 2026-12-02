using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;

namespace ImmoSphere.Api.Dtos.Avis;

/// <summary>
/// Convertit les paramètres HTTP des avis en entiers. Seul le format est vérifié ici :
/// les limites (<see cref="PaginationAvis.PageMin"/>, taille de <see cref="PaginationAvis.TailleMin"/> à <see cref="PaginationAvis.TailleMax"/>) sont vérifiées par le service.
/// </summary>
public static class AvisQueryParser
{
    public static bool TryParse(
        AvisQuery query,
        out int page,
        out int taillePage,
        [NotNullWhen(false)] out ApiError? erreur)
    {
        taillePage = 0;

        if (!TryEntier(query.Page, PaginationAvis.PageParDefaut, out page))
        {
            erreur = new ApiError(
                ApiErrorCodes.InvalidPage,
                $"La page doit être un entier supérieur ou égal à {PaginationAvis.PageMin}.");
            return false;
        }

        if (!TryEntier(query.PageSize, PaginationAvis.TailleParDefaut, out taillePage))
        {
            erreur = new ApiError(
                ApiErrorCodes.InvalidPageSize,
                $"La taille de page doit être un entier entre {PaginationAvis.TailleMin} et {PaginationAvis.TailleMax}.");
            return false;
        }

        erreur = null;
        return true;
    }

    /// <summary>Code d'erreur stable d'un paramètre de pagination refusé par le service.</summary>
    public static string CodeErreur(ParametrePaginationAvis parametre) => parametre switch
    {
        ParametrePaginationAvis.Page => ApiErrorCodes.InvalidPage,
        _ => ApiErrorCodes.InvalidPageSize,
    };

    /// <summary>Absent ou vide : <paramref name="parDefaut"/>. Faux si ce n'est pas un entier.</summary>
    private static bool TryEntier(string? valeur, int parDefaut, out int resultat)
    {
        if (string.IsNullOrWhiteSpace(valeur))
        {
            resultat = parDefaut;
            return true;
        }

        return int.TryParse(valeur.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out resultat);
    }
}
