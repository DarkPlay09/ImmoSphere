using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Domain.Repository;

public interface IBienRepository
{
    /// <summary>
    /// Crée le brouillon minimal d'un bien pour l'utilisateur Identity indiqué.
    /// </summary>
    Task<ResultatCreationBrouillonBien> CreateDraftAsync(
        string identityUserId,
        int typeBienId,
        int typeTransactionId,
        CancellationToken cancellationToken);

    Task<DonneesQuotaCreationAnnonce?> GetCreationQuotaDataAsync(
        string identityUserId,
        DateOnly currentDate,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<BienRechercheResume>> GetMyFavoritesAsync(
        string identityUserId,
        CancellationToken cancellationToken,
        bool withoutActiveNotaryAssociation = false);

    /// <summary>
    /// Annonces publiées de l'agence de l'utilisateur (ou les siennes s'il est particulier) et formule active de
    /// l'agence : données du contrôle de quota à la publication. <c>null</c> si l'utilisateur est inconnu.
    /// </summary>
    Task<DonneesQuotaPublicationAnnonce?> GetPublicationQuotaDataAsync(
        string identityUserId,
        DateOnly currentDate,
        CancellationToken cancellationToken);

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

    Task<DonneesCompletudeBrouillon?> GetDraftCompletenessDataAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken);

    Task<DonneesCompletudeBrouillon?> GetPublicationCompletenessDataAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken);

    Task<StatutPublicationAnnonce> PublishAsync(
        string identityUserId,
        int bienId,
        DateTime publicationDateUtc,
        CancellationToken cancellationToken);

    Task<StatutRetraitAnnonce> WithdrawAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken);

    // Task → opération asynchrone
    // CancellationToken → transmet l'annulation depuis la requête HTTP jusqu'à la BD
    public Task<Bien> GetBienByIdAsync(int id, CancellationToken cancellationToken);

    // Récupère les biens uniquement visibles et publiés
    public Task<Bien> GetPublishedBienByIdAsync(int id, CancellationToken cancellationToken);
    
    /// <summary>
    /// Recherche les biens visibles et publiés avec filtres, tri et pagination.
    /// </summary>
    Task<IReadOnlyList<BienRechercheResume>> GetSimilarAsync(int id, CancellationToken cancellationToken, bool sameTransactionOnly = false, int? page = null);

    Task<ResultatRechercheBiens> SearchAsync(CriteresRechercheBiens criteres, CancellationToken cancellationToken);
}
