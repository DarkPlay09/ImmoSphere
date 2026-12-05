using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Api.Dtos.GestionAgence;

/// <summary>Paramètres de <c>GET /api/gestion/agence/rendez-vous</c> ; aucun identifiant d'agence.</summary>
public sealed class RendezVousAgenceQueryDto
{
    /// <summary>Texte cherché dans le bien (titre, commune, code postal, rue non confidentielle) et le client.</summary>
    public string? Q { get; init; }

    /// <summary>Identifiant d'un agent de l'agence ; un autre identifiant donne 400 <c>AGENCE_VALUE_UNKNOWN</c>.</summary>
    public int? Agent { get; init; }

    /// <summary>Identifiant d'un bien de l'agence ; un autre identifiant donne 400 <c>AGENCE_VALUE_UNKNOWN</c>.</summary>
    public int? Bien { get; init; }

    /// <summary><c>A_TRAITER</c>, <c>A_VENIR</c>, <c>PASSES</c>, <c>ANNULES</c> ou <c>REFUSES</c> ; vide pour tous.</summary>
    public string? Statut { get; init; }

    /// <summary><c>CETTE_SEMAINE</c>, <c>CE_MOIS</c> ou <c>MOIS_PROCHAIN</c> ; vide pour toutes les périodes.</summary>
    public string? Periode { get; init; }

    /// <summary>Page demandée, à partir de 1.</summary>
    public int? Page { get; init; }

    /// <summary>Taille de page : 10 par défaut, ramenée à 50 au maximum.</summary>
    public int? PageSize { get; init; }
}

/// <summary>Une page des rendez-vous de l'agence (<c>GET /api/gestion/agence/rendez-vous</c>).</summary>
public sealed record RendezVousAgenceResponseDto(
    IReadOnlyList<RendezVousAgenceItemDto> Items,
    int Total,
    int Page,
    int PageSize,
    RendezVousAgenceCountsDto Counts,
    IReadOnlyList<RendezVousAgencePropertyOptionDto> Properties);

public sealed record RendezVousAgenceItemDto(
    int Id,
    DateTime DateTimeUtc,
    int? DurationMinutes,
    string Status,
    bool HasPendingModification,
    bool IsOwnListing,
    RendezVousAgencePropertyDto Property,
    RendezVousAgenceClientDto Client,
    RendezVousAgenceAgentDto Agent);

public sealed record RendezVousAgencePropertyDto(
    int Id,
    string Title,
    string? ImageUrl,
    string? Street,
    string? Number,
    string? PostalCode,
    string? City,
    decimal? Price,
    decimal? LivingArea,
    string? Peb,
    string TransactionType);

/// <summary>Données du demandeur limitées à celles affichées par la maquette (cartes et tiroir).</summary>
public sealed record RendezVousAgenceClientDto(
    string FirstName,
    string LastName,
    string? Phone,
    string? Email);

/// <summary>Agent responsable du bien : identifiant, nom et photo, aucune coordonnée privée.</summary>
public sealed record RendezVousAgenceAgentDto(
    int Id,
    string FirstName,
    string LastName,
    string? PhotoUrl);

public sealed record RendezVousAgenceCountsDto(
    int Pending,
    int Upcoming,
    int Past,
    int Cancelled,
    int Refused,
    int UpcomingThisWeek);

public sealed record RendezVousAgencePropertyOptionDto(int Id, string Title);

public static class RendezVousAgenceDtoMapper
{
    public static RendezVousAgenceResponseDto ToDto(PageRendezVousAgence page) => new(
        page.RendezVous.Select(ToDto).ToList(),
        page.Total,
        page.Page,
        page.TaillePage,
        new RendezVousAgenceCountsDto(
            page.Compteurs.ATraiter,
            page.Compteurs.AVenir,
            page.Compteurs.Passes,
            page.Compteurs.Annules,
            page.Compteurs.Refuses,
            page.Compteurs.ConfirmesCetteSemaine),
        page.Biens.Select(b => new RendezVousAgencePropertyOptionDto(b.Id, b.Titre)).ToList());

    private static RendezVousAgenceItemDto ToDto(RendezVousAgence rdv) => new(
        rdv.Id,
        rdv.DateHeureUtc,
        rdv.DureeMinutes,
        rdv.Statut,
        rdv.ModificationEnAttente,
        rdv.EstAnnonceDuGestionnaire,
        new RendezVousAgencePropertyDto(
            rdv.Bien.Id,
            rdv.Bien.Titre,
            rdv.Bien.ImagePrincipale,
            rdv.Bien.Rue,
            rdv.Bien.Numero,
            rdv.Bien.CodePostal,
            rdv.Bien.Localite,
            rdv.Bien.Prix,
            rdv.Bien.SurfaceHabitable,
            rdv.Bien.Peb,
            rdv.Bien.TypeTransaction),
        new RendezVousAgenceClientDto(
            rdv.Client.Prenom,
            rdv.Client.Nom,
            rdv.Client.Telephone,
            rdv.Client.Email),
        new RendezVousAgenceAgentDto(
            rdv.Agent.Id,
            rdv.Agent.Prenom,
            rdv.Agent.Nom,
            rdv.Agent.Photo));
}
