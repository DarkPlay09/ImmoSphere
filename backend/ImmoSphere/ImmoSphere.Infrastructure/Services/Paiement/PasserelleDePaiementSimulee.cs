using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Infrastructure.Services.Paiement;

/// <summary>Configuration de la simulation de paiement (section <c>Paiement:Simulation</c>).</summary>
public sealed class ConfigurationPaiementSimule
{
    /// <summary>Autorise le refus simulé demandé par le client ; faux par défaut, vrai en Development.</summary>
    public bool Active { get; init; }
}

/// <summary>
/// Passerelle de paiement simulée (aucun prestataire réel, aucune donnée bancaire) : confirme toujours,
/// sauf si le client demande un refus et que la simulation est activée par la configuration.
/// </summary>
public sealed class PasserelleDePaiementSimulee : IPasserelleDePaiement
{
    private readonly ConfigurationPaiementSimule _configuration;

    public PasserelleDePaiementSimulee(ConfigurationPaiementSimule configuration)
    {
        _configuration = configuration;
    }

    public bool SimulationDeRefusDisponible => _configuration.Active;

    public Task<ResultatPaiement> DemanderPaiementAsync(DemandePaiement demande, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        bool refusSimule = _configuration.Active && demande.Simulation == SimulationPaiement.Refus;
        return Task.FromResult(refusSimule ? ResultatPaiement.Refuse : ResultatPaiement.Confirme);
    }
}
