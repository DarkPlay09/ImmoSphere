using System.Text.Json.Serialization;

namespace ImmoSphere.Api.Dtos.Avis;

/// <summary>
/// Réponse de <c>GET /api/agences/{agenceId}/avis</c>, identique au modèle <c>AvisPage</c> du front
/// (<c>shared/avis/models/avis.model.ts</c>).
/// </summary>
public class AvisPageDto
{
    /// <summary>Note moyenne arrondie à une décimale ; <c>null</c> sans avis (toujours écrite dans le JSON).</summary>
    public double? AverageRating { get; init; }

    public int ReviewCount { get; init; }

    /// <summary>Toujours les notes de 5 à 1, avec 0 pour une note sans avis.</summary>
    public List<RatingCountDto> RatingDistribution { get; init; } = [];

    public int Page { get; init; }

    public int PageSize { get; init; }

    /// <summary>Avis de la page, du plus récent au plus ancien ; vide au-delà de la dernière page.</summary>
    public List<AvisDto> Reviews { get; init; } = [];
}

public class RatingCountDto
{
    public int Rating { get; init; }

    public int Count { get; init; }
}

public class AvisDto
{
    public int Id { get; init; }

    /// <summary>« Prénom + initiale du nom » ; jamais d'e-mail ni d'identifiant d'utilisateur.</summary>
    public string AuthorName { get; init; } = string.Empty;

    public int Rating { get; init; }

    public string Comment { get; init; } = string.Empty;

    /// <summary>Date UTC, sérialisée en ISO 8601 avec « Z » (« 2026-10-01T09:30:00Z »).</summary>
    public DateTime PublishedAt { get; init; }

    /// <summary><c>true</c> uniquement si l'utilisateur connecté a déjà signalé cet avis ; jamais d'autre information.</summary>
    public bool ReportedByCurrentUser { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AvisReplyDto? Reply { get; init; }
}

public class AvisReplyDto
{
    public string Text { get; init; } = string.Empty;
    public DateTime PublishedAt { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTime? ModifiedAt { get; init; }
}
