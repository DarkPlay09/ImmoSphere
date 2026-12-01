using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Domain.Repository;

public interface IRendezVousRepository
{
    Task<ResultatCreationRendezVous> CreateAsync(
        string identityUserId,
        int bienID,
        int disponibiliteId,
        CancellationToken cancellationToken = default);
    
    Task<int?> FindUtilisateurIdAsync(
        string identityUserId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RendezVousResume>> GetMesDemandesAsync(
        int utilisateurId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RendezVousResume>> GetDemandesRecuesAsync(
        int utilisateurId,
        CancellationToken cancellationToken = default);

    Task<StatutTraitementRendezVous> TraiterAsync(
        string identityUserId,
        int rendezVousId,
        bool accepter,
        CancellationToken cancellationToken = default);
    
    Task<ResultatPropositionModification> ProposerModificationAsync(
        string identityUserId,
        int rendezVousId,
        int nouvelleDisponibiliteId,
        CancellationToken cancellationToken = default);
    
    Task<ConsultationModificationsRendezVous> ConsulterModificationsAsync(
        string identityUserId,
        int rendezVousId,
        CancellationToken cancellationToken = default);

    Task<StatutTraitementModification> TraiterModificationAsync(
        string identityUserId,
        int rendezVousId,
        int modificationId,
        bool accepter,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<int>> ExpirerModificationsAsync(
        CancellationToken cancellationToken = default);
    
    Task<StatutAnnulationRendezVous> AnnulerAsync(
        string identityUserId,
        int rendezVousId,
        string? motif,
        CancellationToken cancellationToken = default);
}