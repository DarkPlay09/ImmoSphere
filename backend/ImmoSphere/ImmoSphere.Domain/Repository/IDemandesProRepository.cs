using ImmoSphere.Domain.Core.Admin;

namespace ImmoSphere.Domain.Repository;

/// <summary>Accès aux demandes de création d'agence et de vérification notaire (UC 39).</summary>
public interface IDemandesProRepository
{
    Task<PageDemandesPro> ListAsync(RechercheDemandesPro recherche, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DemandeProResume>> ListRecentesEnAttenteAsync(int nombre, CancellationToken cancellationToken = default);

    Task<int> CountEnAttenteAsync(CancellationToken cancellationToken = default);

    Task<DemandeProDetail?> GetDetailAsync(ReferenceDemandePro reference, CancellationToken cancellationToken = default);

    Task<FichierJustificatif?> GetJustificatifAsync(
        ReferenceDemandePro reference,
        int justificatifId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Enregistre la décision de façon atomique : une demande déjà décidée n'est jamais retraitée.
    /// L'acceptation d'une vérification notaire marque le notaire comme vérifié.
    /// </summary>
    Task<SortieDecisionDemandePro> DeciderAsync(
        ReferenceDemandePro reference,
        int adminId,
        DecisionDemandePro decision,
        CancellationToken cancellationToken = default);
}
