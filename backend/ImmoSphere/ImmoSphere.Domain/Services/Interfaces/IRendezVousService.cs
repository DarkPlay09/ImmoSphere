using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Domain.Services.Interfaces;

public interface IRendezVousService
{
    Task<IReadOnlyList<CreneauVisite>> GetDisponibilitesAsync(
        int bienId,
        CancellationToken cancellationToken = default);

    Task<ResultatCreationRendezVous> CreateAsync(
        string identityUserId,
        int bienId,
        int disponibiliteId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RendezVousResume>> GetMesDemandesAsync(
        string identityUserId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RendezVousResume>> GetDemandesRecuesAsync(
        string identityUserId,
        CancellationToken cancellationToken = default);

    Task<StatutTraitementRendezVous> AccepterAsync(
        string identityUserId,
        int rendezVousId,
        CancellationToken cancellationToken = default);

    Task<StatutTraitementRendezVous> RefuserAsync(
        string identityUserId,
        int rendezVousId,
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
    
    Task<StatutAnnulationRendezVous> AnnulerAsync(
        string identityUserId,
        int rendezVousId,
        string? motif,
        CancellationToken cancellationToken = default);
}