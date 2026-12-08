using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>
/// Prestataire de paiement des abonnements d'agence (UC24, US 24.2 et 24.4). Remplacer la simulation
/// par un vrai prestataire ne demande qu'une nouvelle implémentation de cette interface.
/// </summary>
public interface IPasserelleDePaiement
{
    /// <summary>Indique si le client peut demander un refus simulé (démonstration uniquement).</summary>
    bool SimulationDeRefusDisponible { get; }

    /// <summary>Demande le paiement et renvoie sa confirmation ou son refus.</summary>
    Task<ResultatPaiement> DemanderPaiementAsync(DemandePaiement demande, CancellationToken cancellationToken);
}
