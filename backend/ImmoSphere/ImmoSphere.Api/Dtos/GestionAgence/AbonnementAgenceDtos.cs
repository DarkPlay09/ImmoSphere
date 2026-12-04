using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Api.Dtos.GestionAgence;

/// <summary>
/// Abonnement de l'agence (<c>GET /api/gestion/agence/abonnement</c>), en consultation seule.
/// Aucune donnée de facturation ni de paiement.
/// </summary>
public sealed class AbonnementAgenceResponseDto
{
    /// <summary>Souscription active de l'agence ; <c>null</c> s'il n'y en a aucune.</summary>
    public SouscriptionAgenceResponseDto? Subscription { get; init; }

    /// <summary>Nombre maximal d'annonces de l'agence (formule, sinon limite par défaut des agences).</summary>
    public int ListingLimit { get; init; }

    public int PublishedListingsCount { get; init; }

    public int AgentsCount { get; init; }
}

public sealed class SouscriptionAgenceResponseDto
{
    /// <summary>Code stable du statut ; seule une souscription active est renvoyée.</summary>
    public string Status { get; init; } = AbonnementAgenceDtoMapper.StatutActif;

    public string PlanName { get; init; } = string.Empty;

    /// <summary>Durée de la formule en jours ; <c>null</c> si elle n'est pas renseignée.</summary>
    public int? DurationDays { get; init; }

    /// <summary>Dates au format ISO (« 2026-12-04 ») ; <c>null</c> si elles ne sont pas renseignées.</summary>
    public DateOnly? StartDate { get; init; }

    public DateOnly? EndDate { get; init; }
}

public static class AbonnementAgenceDtoMapper
{
    public const string StatutActif = "ACTIVE";

    public static AbonnementAgenceResponseDto ToDto(AbonnementAgence abonnement) => new()
    {
        Subscription = abonnement.Souscription is { } souscription
            ? new SouscriptionAgenceResponseDto
            {
                PlanName = souscription.NomFormule,
                DurationDays = souscription.DureeJours,
                StartDate = souscription.DateDebut,
                EndDate = souscription.DateFin,
            }
            : null,
        ListingLimit = abonnement.LimiteAnnonces,
        PublishedListingsCount = abonnement.Capacites.AnnoncesPubliees,
        AgentsCount = abonnement.Capacites.Agents,
    };
}
