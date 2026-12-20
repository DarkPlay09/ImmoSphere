using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Api.Dtos.GestionAgence;

/// <summary>Paramètres de <c>GET /api/gestion/agence/annonces</c> ; aucun identifiant d'agence.</summary>
public sealed class AnnoncesAgenceQueryDto
{
    /// <summary>Texte cherché dans le titre, la commune, le code postal et la rue (sans casse).</summary>
    public string? Q { get; init; }

    /// <summary>Identifiant d'un agent de l'agence ; un autre identifiant donne 400 <c>AGENCE_VALUE_UNKNOWN</c>.</summary>
    public int? Agent { get; init; }

    /// <summary><c>PUBLIEE</c>, <c>BROUILLON</c>, <c>RETIREE</c> ou <c>ARCHIVEE</c> ; vide pour toutes.</summary>
    public string? Statut { get; init; }

    /// <summary>Identifiant du type de transaction (référentiel <c>GET /api/biens/filtres</c>).</summary>
    public int? Transaction { get; init; }

    /// <summary>Identifiant du type de bien (référentiel <c>GET /api/biens/filtres</c>).</summary>
    public int? Type { get; init; }

    /// <summary><c>RECENTES</c> (par défaut), <c>PRIX_CROISSANT</c> ou <c>PRIX_DECROISSANT</c>.</summary>
    public string? Tri { get; init; }

    /// <summary>Page demandée, à partir de 1.</summary>
    public int? Page { get; init; }

    /// <summary>Taille de page : 10 par défaut, ramenée à 50 au maximum.</summary>
    public int? PageSize { get; init; }
}

/// <summary>Une page des annonces de l'agence (<c>GET /api/gestion/agence/annonces</c>).</summary>
public sealed record AnnoncesAgenceResponseDto(
    IReadOnlyList<AnnonceAgenceResponseDto> Items,
    int Total,
    int Page,
    int PageSize,
    AnnoncesAgenceCountsDto Counts,
    AnnoncesAgenceIndicatorsDto Indicators);

/// <summary>
/// Annonce d'un agent de l'agence. <c>PublicationStatus</c> : <c>Brouillon</c>, <c>Publiee</c>, <c>Retiree</c>
/// ou <c>RetireeParModeration</c> ; <c>CommercialStatus</c> : <c>Disponible</c>, <c>Sous option</c>, <c>Vendu</c>,
/// <c>Loué</c> ou <c>null</c> (mêmes valeurs que la page personnelle « Mes annonces »).
/// </summary>
public sealed record AnnonceAgenceResponseDto(
    int Id,
    string Title,
    string? ImageUrl,
    string? Street,
    string? PostalCode,
    string? City,
    decimal? Price,
    decimal? LivingArea,
    string TransactionType,
    string PublicationStatus,
    string? CommercialStatus,
    bool Archived,
    DateTime? LastModifiedUtc,
    AnnonceAgenceAgentDto Agent,
    bool IsOwnListing);

/// <summary>Agent responsable : identifiant, nom et photo, aucune coordonnée.</summary>
public sealed record AnnonceAgenceAgentDto(int Id, string FirstName, string LastName, string? PhotoUrl);

public sealed record AnnoncesAgenceCountsDto(int All, int Published, int Drafts, int Withdrawn, int Archived);

public sealed record AnnoncesAgenceIndicatorsDto(int Active, int UnderOption, int Drafts, int SoldThisQuarter);

/// <summary>Corps de <c>PUT /api/gestion/agence/annonces/{bienId}/agent</c>.</summary>
public sealed record ReattribuerAgentAnnonceRequestDto(int AgentId);

public static class AnnoncesAgenceDtoMapper
{
    public static AnnoncesAgenceResponseDto ToDto(PageAnnoncesAgence page) => new(
        page.Annonces.Select(ToDto).ToList(),
        page.Total,
        page.Page,
        page.TaillePage,
        new AnnoncesAgenceCountsDto(
            page.Compteurs.Toutes,
            page.Compteurs.Publiees,
            page.Compteurs.Brouillons,
            page.Compteurs.Retirees,
            page.Compteurs.Archivees),
        new AnnoncesAgenceIndicatorsDto(
            page.Indicateurs.Actives,
            page.Indicateurs.SousOption,
            page.Indicateurs.Brouillons,
            page.Indicateurs.VendusCeTrimestre));

    public static AnnonceAgenceResponseDto ToDto(AnnonceAgence annonce) => new(
        annonce.Id,
        annonce.Titre,
        annonce.ImagePrincipale,
        annonce.Adresse.Rue,
        annonce.Adresse.CodePostal,
        annonce.Adresse.Localite,
        annonce.Prix.Montant,
        annonce.Prix.SurfaceHabitable,
        annonce.Prix.TypeTransaction,
        annonce.StatutPublication.ToString(),
        annonce.EtatCommercial,
        annonce.EstArchivee,
        annonce.DerniereModificationUtc,
        new AnnonceAgenceAgentDto(annonce.Agent.Id, annonce.Agent.Prenom, annonce.Agent.Nom, annonce.Agent.Photo),
        annonce.EstAnnonceDuGestionnaire);
}
