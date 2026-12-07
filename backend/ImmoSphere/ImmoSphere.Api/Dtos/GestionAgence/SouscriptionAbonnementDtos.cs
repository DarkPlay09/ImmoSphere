using System.ComponentModel.DataAnnotations;
using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Api.Dtos.GestionAgence;

/// <summary>
/// Catalogue des formules (<c>GET /api/gestion/agence/abonnement/formules</c>) et disponibilité du refus de paiement simulé.
/// </summary>
public sealed record CatalogueFormulesResponseDto(
    IReadOnlyList<FormuleAbonnementResponseDto> Plans,
    bool PaymentSimulationEnabled);

/// <summary>Souscription d'une formule (<c>POST /api/gestion/agence/abonnement/souscription</c>). Aucune donnée bancaire.</summary>
public sealed record SouscriptionAbonnementRequestDto
{
    [Range(1, int.MaxValue)]
    public int PlanId { get; init; }

    /// <summary>Demande un refus simulé ; ignoré si la simulation n'est pas activée côté serveur.</summary>
    public bool SimulateDecline { get; init; }
}

/// <summary>Renouvellement de l'abonnement actif (<c>POST /api/gestion/agence/abonnement/renouvellement</c>).</summary>
public sealed record RenouvellementAbonnementRequestDto
{
    /// <summary>Demande un refus simulé ; ignoré si la simulation n'est pas activée côté serveur.</summary>
    public bool SimulateDecline { get; init; }
}

public static class SouscriptionAbonnementDtoMapper
{
    public static SimulationPaiement ToSimulation(bool simulateDecline) =>
        simulateDecline ? SimulationPaiement.Refus : SimulationPaiement.Acceptation;
}
