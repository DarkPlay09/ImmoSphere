using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Souscription et renouvellement payants de l'abonnement de l'agence du gestionnaire (UC24, US 24.2 et 24.4).</summary>
public interface ISouscriptionAgenceService
{
    /// <summary>Indique si l'interface peut proposer un refus de paiement simulé.</summary>
    bool SimulationDeRefusDisponible { get; }

    /// <summary>Paie puis active la formule choisie pour l'agence, du jour à la fin de la durée de la formule.</summary>
    /// <exception cref="Exceptions.AgenceManagerRequiredException">Si l'utilisateur n'est pas gestionnaire.</exception>
    /// <exception cref="Exceptions.AgenceNonRattacheeException">Si le gestionnaire n'a pas d'agence.</exception>
    /// <exception cref="Exceptions.FormuleIntrouvableException">Si la formule n'existe pas.</exception>
    /// <exception cref="Exceptions.FormuleNonSouscriptibleException">Si la formule n'a ni prix ni durée.</exception>
    /// <exception cref="Exceptions.AbonnementDejaActifException">Si un abonnement actif couvre déjà la date du jour.</exception>
    /// <exception cref="Exceptions.PaiementRefuseException">Si le paiement est refusé (rien n'est créé).</exception>
    Task SouscrireAsync(
        string identityUserId,
        int formuleId,
        SimulationPaiement simulation,
        CancellationToken cancellationToken);

    /// <summary>Paie puis prolonge l'abonnement actif de la durée de sa formule, à partir de son ancienne date de fin.</summary>
    /// <exception cref="Exceptions.AgenceManagerRequiredException">Si l'utilisateur n'est pas gestionnaire.</exception>
    /// <exception cref="Exceptions.AgenceNonRattacheeException">Si le gestionnaire n'a pas d'agence.</exception>
    /// <exception cref="Exceptions.AucunAbonnementActifException">Si l'agence n'a aucun abonnement actif.</exception>
    /// <exception cref="Exceptions.FormuleNonSouscriptibleException">Si la formule ou la souscription n'a pas de période facturable.</exception>
    /// <exception cref="Exceptions.PaiementRefuseException">Si le paiement est refusé (rien ne change).</exception>
    /// <exception cref="Exceptions.SouscriptionModifieeException">Si l'abonnement a changé pendant l'opération.</exception>
    Task RenouvelerAsync(string identityUserId, SimulationPaiement simulation, CancellationToken cancellationToken);
}
