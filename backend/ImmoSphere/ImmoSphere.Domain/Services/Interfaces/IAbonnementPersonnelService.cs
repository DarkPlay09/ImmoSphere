using ImmoSphere.Domain.Core.Abonnement;
using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Gestion de l'abonnement Premium d'un propriétaire particulier (consultation, souscription, renouvellement, résiliation).</summary>
public interface IAbonnementPersonnelService
{
    bool SimulationDeRefusDisponible { get; }

    Task<AbonnementPersonnel> GetAbonnementAsync(string identityUserId, CancellationToken cancellationToken);

    Task<IReadOnlyList<FormuleAbonnementDisponible>> GetFormulesAsync(string identityUserId, CancellationToken cancellationToken);

    Task<AbonnementPersonnel> SouscrireAsync(
        string identityUserId,
        int formuleId,
        SimulationPaiement simulation,
        CancellationToken cancellationToken);

    Task<AbonnementPersonnel> RenouvelerAsync(
        string identityUserId,
        SimulationPaiement simulation,
        CancellationToken cancellationToken);

    Task<AbonnementPersonnel> ResilierAsync(string identityUserId, CancellationToken cancellationToken);
}
