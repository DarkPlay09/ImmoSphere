using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Api.Dtos.GestionAgence;

/// <summary>Fonctionnalités incluses dans le compte ou la formule (A1, A3, A4).</summary>
public sealed record FonctionnalitesAbonnementResponseDto(
    bool UnlimitedListings,
    bool AiImageEditing,
    bool VirtualTour360);

/// <summary>
/// Abonnement de l'agence (<c>GET /api/gestion/agence/abonnement</c>, <c>POST /api/gestion/agence/abonnement/resiliation</c>).
/// Aucune donnée de facturation ni de paiement.
/// </summary>
public sealed class AbonnementAgenceResponseDto
{
    /// <summary>Souscription active ou résiliée en cours de l'agence ; <c>null</c> s'il n'y en a aucune.</summary>
    public SouscriptionAgenceResponseDto? Subscription { get; init; }

    /// <summary>Nombre maximal d'annonces publiées actives ; <c>null</c> lorsque les annonces sont illimitées (Premium).</summary>
    public int? ListingLimit { get; init; }

    /// <summary>Limite gratuite de référence issue de la règle unique du quota (utilisée dans le comparatif).</summary>
    public int FreeListingLimit { get; init; } = RegleAbonnementAgence.LimiteGratuiteParDefaut;

    public int PublishedListingsCount { get; init; }

    public int AgentsCount { get; init; }

    public FonctionnalitesAbonnementResponseDto Features { get; init; } = new(false, false, true);
}

public sealed class SouscriptionAgenceResponseDto
{
    /// <summary>Code stable du statut : <c>ACTIVE</c> ou <c>CANCELLED</c>.</summary>
    public string Status { get; init; } = AbonnementAgenceDtoMapper.StatutActif;

    public string PlanName { get; init; } = string.Empty;

    /// <summary>Durée de la formule en jours ; <c>null</c> si elle n'est pas renseignée.</summary>
    public int? DurationDays { get; init; }

    /// <summary>Dates au format ISO (« 2026-12-04 ») ; <c>null</c> si elles ne sont pas renseignées.</summary>
    public DateOnly? StartDate { get; init; }

    public DateOnly? EndDate { get; init; }
}

/// <summary>Formule disponible (<c>GET /api/gestion/agence/abonnement/formules</c>).</summary>
public sealed class FormuleAbonnementResponseDto
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public int? DurationDays { get; init; }

    /// <summary>Limite d'annonces ; <c>null</c> si illimitée.</summary>
    public int? ListingLimit { get; init; }

    public bool IsCurrent { get; init; }

    /// <summary>Prix de la période en euros ; <c>null</c> s'il n'est pas renseigné.</summary>
    public decimal? Price { get; init; }

    public FonctionnalitesAbonnementResponseDto Features { get; init; } = new(false, false, true);
}

public static class AbonnementAgenceDtoMapper
{
    public const string StatutActif = "ACTIVE";
    public const string StatutResilie = "CANCELLED";

    public static FonctionnalitesAbonnementResponseDto ToDto(FonctionnalitesAbonnement fonctionnalites) =>
        new(
            fonctionnalites.AnnoncesIllimitees,
            fonctionnalites.RetouchePhotoIa,
            fonctionnalites.Visites360);

    public static SouscriptionAgenceResponseDto? ToDto(SouscriptionAgence? souscription) =>
        souscription is null
            ? null
            : new SouscriptionAgenceResponseDto
            {
                Status = souscription.Statut == StatutSouscriptionAgence.Resilie ? StatutResilie : StatutActif,
                PlanName = souscription.NomFormule,
                DurationDays = souscription.DureeJours,
                StartDate = souscription.DateDebut,
                EndDate = souscription.DateFin,
            };

    public static AbonnementAgenceResponseDto ToDto(AbonnementAgence abonnement) => new()
    {
        Subscription = ToDto(abonnement.Souscription),
        ListingLimit = abonnement.LimiteAnnonces,
        FreeListingLimit = abonnement.LimiteGratuite,
        PublishedListingsCount = abonnement.Capacites.AnnoncesPubliees,
        AgentsCount = abonnement.Capacites.Agents,
        Features = ToDto(abonnement.FonctionnalitesEffectives),
    };

    public static IReadOnlyList<FormuleAbonnementResponseDto> ToDtos(
        IReadOnlyList<FormuleAbonnementDisponible> formules) =>
        formules
            .Select(formule => new FormuleAbonnementResponseDto
            {
                Id = formule.Id,
                Name = formule.Nom,
                DurationDays = formule.DureeJours,
                ListingLimit = formule.LimiteAnnonces,
                IsCurrent = formule.EstActuelle,
                Price = formule.Prix,
                Features = ToDto(formule.FonctionnalitesEffectives),
            })
            .ToList();
}
