using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Demandes de visite et rendez-vous de l'agence de l'agent gestionnaire connecté (UC26, US 26.4 et 26.5).</summary>
public interface IRendezVousAgenceService
{
    Task<PageRendezVousAgence> ListRendezVousAsync(
        string identityUserId,
        FiltresRendezVousAgence filtres,
        CancellationToken cancellationToken);

    /// <summary>Nombre de demandes de modification de rendez-vous qui attendent la réponse d'un agent de l'agence.</summary>
    Task<int> CompterModificationsEnAttenteAsync(string identityUserId, CancellationToken cancellationToken);
}
