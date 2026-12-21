using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Domain.Core.Abonnement;
using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Api.Dtos.Abonnement;

/// <summary>Statut synthétique de l'abonnement pour tout compte connecté (<c>GET /api/abonnement/statut</c>).</summary>
public sealed record StatutAbonnementCompteResponseDto(
    bool IsPremium,
    string? PlanName,
    FonctionnalitesAbonnementResponseDto Features,
    bool IsAgencyMember,
    bool IsAgencyManager);

/// <summary>Abonnement personnel d'un propriétaire particulier (<c>GET /api/abonnement</c>).</summary>
public sealed class AbonnementPersonnelResponseDto
{
    public SouscriptionAgenceResponseDto? Subscription { get; init; }

    public int? ListingLimit { get; init; }

    public int FreeListingLimit { get; init; } = RegleAbonnementAgence.LimiteGratuiteParDefaut;

    public int PublishedListingsCount { get; init; }

    public int AgentsCount { get; init; }

    public FonctionnalitesAbonnementResponseDto Features { get; init; } = new(false, false, true);
}

public static class AbonnementPersonnelDtoMapper
{
    public static StatutAbonnementCompteResponseDto ToDto(StatutFonctionnalitesCompte statut) =>
        new(
            statut.EstPremium,
            statut.NomFormule,
            AbonnementAgenceDtoMapper.ToDto(statut.Fonctionnalites),
            statut.EstMembreAgence,
            statut.EstGestionnaireAgence);

    public static AbonnementPersonnelResponseDto ToDto(AbonnementPersonnel abonnement) => new()
    {
        Subscription = AbonnementAgenceDtoMapper.ToDto(abonnement.Souscription),
        ListingLimit = abonnement.LimiteAnnonces,
        FreeListingLimit = abonnement.LimiteGratuite,
        PublishedListingsCount = abonnement.AnnoncesPubliees,
        AgentsCount = 0,
        Features = AbonnementAgenceDtoMapper.ToDto(abonnement.Fonctionnalites),
    };
}
