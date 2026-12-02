namespace ImmoSphere.Api.Dtos.AchatsAvis;

/// <summary>
/// Élément de <c>GET /api/mes-achats-avis</c>, identique au modèle <c>AchatAvis</c> du front
/// (<c>features/mes-avis/models/achat-avis.model.ts</c>).
/// </summary>
public class AchatAvisDto
{
    public int VenteId { get; init; }

    /// <summary>Date de la vente en UTC (« Acheté le … » sur la maquette).</summary>
    public DateTime PurchasedAt { get; init; }

    public BienAchatDto Bien { get; init; } = new();

    /// <summary>« Prénom + initiale du nom » du vendeur ; jamais d'e-mail ni d'identifiant.</summary>
    public string SellerName { get; init; } = string.Empty;

    /// <summary><c>null</c> tant que l'utilisateur n'a pas publié d'avis (toujours écrit dans le JSON).</summary>
    public AvisVenteDto? Review { get; init; }
}

/// <summary>Ce que la vignette affiche du bien acheté.</summary>
public class BienAchatDto
{
    public int Id { get; init; }

    public string Title { get; init; } = string.Empty;

    public string? City { get; init; }

    public string? ImageUrl { get; init; }
}

/// <summary>Avis de l'utilisateur sur le vendeur ; aussi la réponse de <c>POST /api/ventes/{venteId}/avis</c>.</summary>
public class AvisVenteDto
{
    public int Id { get; init; }

    public int Rating { get; init; }

    public string Comment { get; init; } = string.Empty;

    /// <summary>Date de publication en UTC.</summary>
    public DateTime PublishedAt { get; init; }
}
