using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Api.Dtos.GestionAgence;

/// <summary>
/// Abonnement de l'agence (<c>GET /api/gestion/agence/abonnement</c>, <c>POST /api/gestion/agence/abonnement/resiliation</c>).
/// Aucune donnée de facturation ni de paiement.
/// </summary>
public sealed class AbonnementAgenceResponseDto
{
    /// <summary>Souscription active ou résiliée en cours de l'agence ; <c>null</c> s'il n'y en a aucune.</summary>
    public SouscriptionAgenceResponseDto? Subscription { get; init; }

    /// <summary>Nombre maximal d'annonces de l'agence (formule active, sinon limite par défaut des agences).</summary>
    public int ListingLimit { get; init; }

    public int PublishedListingsCount { get; init; }

    public int AgentsCount { get; init; }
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

    public int ListingLimit { get; init; }

    public bool IsCurrent { get; init; }

    /// <summary>Prix de la période en euros ; <c>null</c> s'il n'est pas renseigné.</summary>
    public decimal? Price { get; init; }
}

public static class AbonnementAgenceDtoMapper
{
    public const string StatutActif = "ACTIVE";
    public const string StatutResilie = "CANCELLED";

    public static AbonnementAgenceResponseDto ToDto(AbonnementAgence abonnement) => new()
    {
        Subscription = abonnement.Souscription is { } souscription
            ? new SouscriptionAgenceResponseDto
            {
                Status = souscription.Statut == StatutSouscriptionAgence.Resilie ? StatutResilie : StatutActif,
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
            })
            .ToList();
}
