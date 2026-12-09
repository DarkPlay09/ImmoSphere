using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Repository;

/// <summary>Lecture des demandes de visite et rendez-vous des agents d'une agence (UC26, US 26.4 et 26.5).</summary>
public interface IRendezVousAgenceRepository
{
    /// <summary>Vrai si l'utilisateur est un agent de l'agence (même définition que la page Équipe).</summary>
    Task<bool> IsAgentOfAgenceAsync(int agenceId, int agentId, CancellationToken cancellationToken);

    /// <summary>Vrai si le bien appartient à un agent de l'agence.</summary>
    Task<bool> IsBienOfAgenceAsync(int agenceId, int bienId, CancellationToken cancellationToken);

    /// <summary>
    /// Rendez-vous dont l'annonceur du bien est un agent de l'agence, filtrés, triés, comptés et paginés par la base.
    /// </summary>
    Task<PageRendezVousAgence> ListRendezVousAsync(
        ContexteRendezVousAgence contexte,
        RechercheRendezVousAgence recherche,
        CancellationToken cancellationToken);

    /// <summary>
    /// Demandes de modification en attente et non expirées, adressées à l'agent du bien (et non au client).
    /// Limité à <paramref name="agentId"/> pour un agent simple.
    /// </summary>
    Task<int> CompterModificationsEnAttenteAsync(
        int agenceId,
        DateTime maintenantUtc,
        CancellationToken cancellationToken,
        int? agentId = null);
}
