using ImmoSphere.Api.Dtos.Avis;
using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Api.Dtos.GestionAgence;

/// <summary>
/// Réponse de <c>GET /api/gestion/agence/avis</c> : le résumé du contrat public <c>AvisPage</c> (UC9),
/// les chiffres d'engagement (UC23) sur tous les avis de l'agence, puis une page des avis filtrés.
/// </summary>
public sealed class AvisGestionPageResponseDto
{
    /// <summary>Note moyenne arrondie à une décimale ; <c>null</c> sans avis.</summary>
    public double? AverageRating { get; init; }

    public int ReviewCount { get; init; }

    /// <summary>Toujours les notes de 5 à 1, avec 0 pour une note sans avis.</summary>
    public List<RatingCountDto> RatingDistribution { get; init; } = [];

    /// <summary>Nombre d'avis de l'agence ayant déjà reçu une réponse officielle (non filtré).</summary>
    public int AnsweredCount { get; init; }

    /// <summary>Nombre d'avis de l'agence encore sans réponse (non filtré).</summary>
    public int UnansweredCount { get; init; }

    /// <summary>Pourcentage arrondi d'avis traités (0 à 100).</summary>
    public int ResponseRate { get; init; }

    public int Page { get; init; }

    public int PageSize { get; init; }

    /// <summary>Nombre d'avis qui correspondent aux filtres, toutes pages confondues.</summary>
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

    /// <summary>Réponse officielle de l'agence (UC23) ; <c>null</c> si l'avis est en attente de réponse.</summary>
    public ReponseAvisResponseDto? Reply { get; init; }

    /// <summary><c>true</c> uniquement si le gestionnaire connecté a déjà signalé cet avis.</summary>
    public bool ReportedByCurrentUser { get; init; }
}

public sealed class BienVenduResponseDto
{
    /// <summary>Code stable : <c>MAISON</c>, <c>APPARTEMENT</c>, <c>STUDIO</c>, <c>VILLA</c>, <c>TERRAIN</c>, <c>COMMERCE_BUREAU</c> ou <c>AUTRE</c>.</summary>
    public string PropertyType { get; init; } = string.Empty;

    public string? Locality { get; init; }
}

/// <summary>Réponse officielle de l'agence associée à un avis (UC23).</summary>
public sealed class ReponseAvisResponseDto
{
    public string Text { get; init; } = string.Empty;

    /// <summary>Nom officiel de l'agence ; aucune donnée personnelle d'un agent.</summary>
    public string AuthorName { get; init; } = string.Empty;

    /// <summary>Date de publication initiale en UTC, sérialisée en ISO 8601.</summary>
    public DateTime PublishedAt { get; init; }

    /// <summary>Date de dernière modification en UTC ; <c>null</c> si jamais modifiée.</summary>
    public DateTime? UpdatedAt { get; init; }
}

/// <summary>Corps de <c>POST</c> et <c>PUT /api/gestion/agence/avis/{avisId}/reponse</c>.</summary>
public sealed class ReponseAvisRequestDto
{
    public string? Texte { get; init; }
}

public static class AvisGestionAgenceDtoMapper
{
    public static AvisGestionPageResponseDto ToDto(
        PageAvisGestionAgence page,
        IReadOnlySet<int>? avisSignales = null) => new()
    {
        AverageRating = page.Resume.NoteMoyenne,
        ReviewCount = page.Resume.NombreAvis,
        RatingDistribution = page.Resume.Repartition
            .Select(niveau => new RatingCountDto { Rating = niveau.Note, Count = niveau.Nombre })
            .ToList(),
        AnsweredCount = page.Engagement.NombreReponses,
        UnansweredCount = page.Engagement.NombreSansReponse,
        ResponseRate = page.Engagement.TauxReponse,
        Page = page.Page,
        PageSize = page.TaillePage,
        ResultCount = page.NombreResultats,
        Reviews = page.Avis.Select(recu => ToDto(recu, avisSignales)).ToList(),
    };

    public static ReponseAvisResponseDto ToDto(ReponseAvis reponse) => new()
    {
        Text = reponse.Texte,
        AuthorName = reponse.NomAuteur,
        PublishedAt = reponse.DatePublication,
        UpdatedAt = reponse.DateModification,
    };

    private static AvisGestionResponseDto ToDto(
        AvisRecuParAgence recu,
        IReadOnlySet<int>? avisSignales) => new()
    {
        Id = recu.Avis.Id,
        AuthorName = recu.Avis.NomAuteur,
        Rating = recu.Avis.Note,
        Comment = recu.Avis.Commentaire,
        PublishedAt = recu.Avis.DatePublication,
        Sale = recu.BienVendu is { } bien
            ? new BienVenduResponseDto { PropertyType = bien.CodeTypeBien, Locality = bien.Localite }
            : null,
        Reply = recu.Reponse is { } reponse ? ToDto(reponse) : null,
        ReportedByCurrentUser = avisSignales?.Contains(recu.Avis.Id) ?? false,
    };
}
