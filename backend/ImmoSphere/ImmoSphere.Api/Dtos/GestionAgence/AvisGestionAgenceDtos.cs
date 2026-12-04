using ImmoSphere.Api.Dtos.Avis;
using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Api.Dtos.GestionAgence;

/// <summary>
/// Réponse de <c>GET /api/gestion/agence/avis</c> : le résumé du contrat public <c>AvisPage</c> (UC9),
/// sur tous les avis de l'agence, puis une page des avis qui correspondent à la recherche.
/// </summary>
public sealed class AvisGestionPageResponseDto
{
    /// <summary>Note moyenne arrondie à une décimale ; <c>null</c> sans avis.</summary>
    public double? AverageRating { get; init; }

    public int ReviewCount { get; init; }

    /// <summary>Toujours les notes de 5 à 1, avec 0 pour une note sans avis.</summary>
    public List<RatingCountDto> RatingDistribution { get; init; } = [];

    public int Page { get; init; }

    public int PageSize { get; init; }

    /// <summary>Nombre d'avis qui correspondent à la recherche, toutes pages confondues.</summary>
    public int ResultCount { get; init; }

    public List<AvisGestionResponseDto> Reviews { get; init; } = [];
}

public sealed class AvisGestionResponseDto
{
    public int Id { get; init; }

    /// <summary>« Prénom + initiale du nom » ; jamais d'e-mail ni d'identifiant d'utilisateur.</summary>
    public string AuthorName { get; init; } = string.Empty;

    public int Rating { get; init; }

    public string Comment { get; init; } = string.Empty;

    /// <summary>Date UTC, sérialisée en ISO 8601.</summary>
    public DateTime PublishedAt { get; init; }

    /// <summary>Bien de la vente évaluée (UC13) ; <c>null</c> si l'avis n'est lié à aucune vente.</summary>
    public BienVenduResponseDto? Sale { get; init; }
}

public sealed class BienVenduResponseDto
{
    /// <summary>Code stable : <c>MAISON</c>, <c>APPARTEMENT</c>, <c>STUDIO</c>, <c>VILLA</c>, <c>TERRAIN</c>, <c>COMMERCE_BUREAU</c> ou <c>AUTRE</c>.</summary>
    public string PropertyType { get; init; } = string.Empty;

    public string? Locality { get; init; }
}

public static class AvisGestionAgenceDtoMapper
{
    public static AvisGestionPageResponseDto ToDto(PageAvisGestionAgence page) => new()
    {
        AverageRating = page.Resume.NoteMoyenne,
        ReviewCount = page.Resume.NombreAvis,
        RatingDistribution = page.Resume.Repartition
            .Select(niveau => new RatingCountDto { Rating = niveau.Note, Count = niveau.Nombre })
            .ToList(),
        Page = page.Page,
        PageSize = page.TaillePage,
        ResultCount = page.NombreResultats,
        Reviews = page.Avis.Select(ToDto).ToList(),
    };

    private static AvisGestionResponseDto ToDto(AvisRecuParAgence recu) => new()
    {
        Id = recu.Avis.Id,
        AuthorName = recu.Avis.NomAuteur,
        Rating = recu.Avis.Note,
        Comment = recu.Avis.Commentaire,
        PublishedAt = recu.Avis.DatePublication,
        Sale = recu.BienVendu is { } bien
            ? new BienVenduResponseDto { PropertyType = bien.CodeTypeBien, Locality = bien.Localite }
            : null,
    };
}
