using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Domain.Services.Interfaces;

public interface IBienService
{
    Task<ResultatCreationBrouillonBien> CreateDraftAsync(
        string identityUserId,
        int typeBienId,
        int typeTransactionId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<BienRechercheResume>> GetMyFavoritesAsync(
        string identityUserId,
        CancellationToken cancellationToken,
        bool withoutActiveNotaryAssociation = false);

    Task<IReadOnlyList<BrouillonBienResume>> GetMyDraftsAsync(
        string identityUserId,
        CancellationToken cancellationToken);

    Task<BrouillonBienDetail?> GetDraftAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken);

    Task<StatutModificationBrouillonBien> UpdateDraftAsync(
        string identityUserId,
        int bienId,
        ModificationBrouillonBien modification,
        CancellationToken cancellationToken);

    Task<bool> DeleteListingAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken);

    Task<bool> DeleteDraftAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken);

    Task<ResultatCompletudeBrouillon?> GetDraftCompletenessAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken);

    Task<ResultatPublicationAnnonce> PublishAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken);

    Task<StatutRetraitAnnonce> WithdrawAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken);

    public Task<Bien> GetBienByIdAsync(int id, CancellationToken cancellationToken);

    public Task<Bien> GetPublishedBienByIdAsync(int id, CancellationToken cancellationToken);
    
    /// <summary>
    /// Recherche les biens immobiliers avec filtres, tri et pagination.
    /// </summary>
    Task<IReadOnlyList<BienRechercheResume>> GetSimilarAsync(int id, CancellationToken cancellationToken, bool sameTransactionOnly = false, int? page = null);

    Task<ResultatRechercheBiens> SearchAsync(CriteresRechercheBiens criteres, CancellationToken cancellationToken);
}
