using System.ComponentModel.DataAnnotations;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

public class BienService : IBienService
{
    private readonly IBienRepository _repository;
    private readonly TimeProvider _timeProvider;
    private readonly ConfigurationAnnonces _configuration;

    public BienService(IBienRepository repository)
        : this(repository, TimeProvider.System, new ConfigurationAnnonces())
    {
    }

    public BienService(
        IBienRepository repository,
        TimeProvider timeProvider,
        ConfigurationAnnonces configuration)
    {
        _repository = repository;
        _timeProvider = timeProvider;
        _configuration = configuration;
    }

    public async Task<ResultatCreationBrouillonBien> CreateDraftAsync(
        string identityUserId,
        int typeBienId,
        int typeTransactionId,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identityUserId);

        if (typeBienId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(typeBienId));
        }

        if (typeTransactionId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(typeTransactionId));
        }

        DateOnly currentDate = DateOnly.FromDateTime(
            _timeProvider.GetUtcNow().UtcDateTime);
        DonneesQuotaCreationAnnonce? quota =
            await _repository.GetCreationQuotaDataAsync(
                identityUserId,
                currentDate,
                cancellationToken);

        if (quota is null)
        {
            return new ResultatCreationBrouillonBien(
                StatutCreationBrouillonBien.UtilisateurIntrouvable);
        }

        int? limit = ResolveAdvertisementLimit(quota.EstMembreAgence, quota.NomAbonnementActif);
        if (limit is int max && quota.NombreAnnoncesActives >= max)
        {
            return new ResultatCreationBrouillonBien(
                StatutCreationBrouillonBien.QuotaAtteint,
                Limite: max,
                NombreActuel: quota.NombreAnnoncesActives);
        }

        return await _repository.CreateDraftAsync(
            identityUserId,
            typeBienId,
            typeTransactionId,
            cancellationToken);
    }

    /// <summary>Limite du compte (agence ou particulier) ; <c>null</c> lorsque la formule Premium est active.</summary>
    private int? ResolveAdvertisementLimit(bool isAgencyMember, string? subscriptionName) =>
        RegleAbonnementAgence.LimiteAnnoncesCompte(_configuration, isAgencyMember, subscriptionName);

    /// <summary>
    /// Limite atteinte ou dépassée à la publication ; <c>null</c> si une annonce de plus est permise. Un compte
    /// revenu en gratuit garde ses annonces déjà en ligne, mais n'en publie plus de nouvelles au-delà de la limite.
    /// </summary>
    private async Task<(int Limite, int Actuel)?> FindReachedPublicationLimitAsync(
        string identityUserId,
        CancellationToken cancellationToken)
    {
        DonneesQuotaPublicationAnnonce? quota = await _repository.GetPublicationQuotaDataAsync(
            identityUserId,
            DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime),
            cancellationToken);
        if (quota is null)
        {
            return null;
        }

        int? limit = ResolveAdvertisementLimit(quota.EstMembreAgence, quota.NomAbonnementActif);
        return limit is int max && quota.NombreAnnoncesPubliees >= max
            ? (max, quota.NombreAnnoncesPubliees)
            : null;
    }

    public Task<IReadOnlyList<BienRechercheResume>> GetMyFavoritesAsync(
        string identityUserId,
        CancellationToken cancellationToken,
        bool withoutActiveNotaryAssociation = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identityUserId);
        return _repository.GetMyFavoritesAsync(identityUserId, cancellationToken, withoutActiveNotaryAssociation);
    }

    public Task<IReadOnlyList<BrouillonBienResume>> GetMyDraftsAsync(
        string identityUserId,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identityUserId);
        return _repository.GetMyDraftsAsync(identityUserId, cancellationToken);
    }

    public Task<BrouillonBienDetail?> GetDraftAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken)
    {
        ValidateIdentityAndBienId(identityUserId, bienId);
        return _repository.GetDraftAsync(
            identityUserId,
            bienId,
            cancellationToken);
    }

    public Task<StatutModificationBrouillonBien> UpdateDraftAsync(
        string identityUserId,
        int bienId,
        ModificationBrouillonBien modification,
        CancellationToken cancellationToken)
    {
        ValidateIdentityAndBienId(identityUserId, bienId);
        ArgumentNullException.ThrowIfNull(modification);

        if (modification.TypeBienId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(modification.TypeBienId));
        }

        if (modification.TypeTransactionId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(modification.TypeTransactionId));
        }

        ValidateOptionalIdentifier(modification.PebBienId);
        ValidateOptionalIdentifier(modification.EtatId);
        ValidateOptionalIdentifier(modification.EtatVenteId);
        ValidateOptionalIdentifier(modification.TypeConfigurationId);
        ValidateOptionalIdentifier(modification.ProvinceId);
        ValidateOptionalIdentifier(modification.TypeChauffageId);

        if (modification.Titre?.Length > 150)
        {
            throw new ArgumentException(
                "Le titre ne peut pas dépasser 150 caractères.",
                nameof(modification));
        }

        if (modification.AnneeConstruction is <= 0 or > 9999)
        {
            throw new ArgumentOutOfRangeException(
                nameof(modification.AnneeConstruction));
        }

        ValidatePositiveValue(modification.Prix, nameof(modification.Prix));
        ValidatePositiveValue(
            modification.SurfaceHabitable,
            nameof(modification.SurfaceHabitable));
        ValidatePositiveValue(
            modification.SurfaceJardin,
            nameof(modification.SurfaceJardin));
        ValidatePositiveValue(
            modification.SurfaceTerrain,
            nameof(modification.SurfaceTerrain));
        ValidatePositiveValue(
            modification.SurfaceTerrasse,
            nameof(modification.SurfaceTerrasse));

        ValidateNonNegativeValue(
            modification.NombreChambres,
            nameof(modification.NombreChambres));
        ValidateNonNegativeValue(
            modification.NombreSallesDeBain,
            nameof(modification.NombreSallesDeBain));
        ValidateNonNegativeValue(
            modification.NombreToilettes,
            nameof(modification.NombreToilettes));
        ValidateNonNegativeValue(
            modification.NombreEtages,
            nameof(modification.NombreEtages));

        return _repository.UpdateDraftAsync(
            identityUserId,
            bienId,
            modification,
            cancellationToken);
    }

    public Task<bool> DeleteListingAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken)
    {
        ValidateIdentityAndBienId(identityUserId, bienId);
        return _repository.DeleteListingAsync(identityUserId, bienId, cancellationToken);
    }

    public Task<bool> DeleteDraftAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken)
    {
        ValidateIdentityAndBienId(identityUserId, bienId);
        return _repository.DeleteDraftAsync(
            identityUserId,
            bienId,
            cancellationToken);
    }

    public async Task<ResultatCompletudeBrouillon?> GetDraftCompletenessAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken)
    {
        ValidateIdentityAndBienId(identityUserId, bienId);

        DonneesCompletudeBrouillon? data =
            await _repository.GetDraftCompletenessDataAsync(
                identityUserId,
                bienId,
                cancellationToken);

        if (data is null)
        {
            return null;
        }

        return EvaluateCompleteness(data);
    }

    public async Task<ResultatPublicationAnnonce> PublishAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken)
    {
        ValidateIdentityAndBienId(identityUserId, bienId);

        DonneesCompletudeBrouillon? data =
            await _repository.GetPublicationCompletenessDataAsync(
                identityUserId,
                bienId,
                cancellationToken);

        if (data is null)
        {
            StatutPublicationAnnonce state = await _repository.PublishAsync(
                identityUserId,
                bienId,
                _timeProvider.GetUtcNow().UtcDateTime,
                cancellationToken);
            return new ResultatPublicationAnnonce(state);
        }

        ResultatCompletudeBrouillon completeness =
            EvaluateCompleteness(data);
        if (!completeness.EstComplet)
        {
            return new ResultatPublicationAnnonce(
                StatutPublicationAnnonce.Incomplete,
                completeness.ChampsManquants);
        }

        if (await FindReachedPublicationLimitAsync(identityUserId, cancellationToken) is { } quotaAtteint)
        {
            return new ResultatPublicationAnnonce(
                StatutPublicationAnnonce.QuotaAtteint,
                Limite: quotaAtteint.Limite,
                NombreActuel: quotaAtteint.Actuel);
        }

        StatutPublicationAnnonce result = await _repository.PublishAsync(
            identityUserId,
            bienId,
            _timeProvider.GetUtcNow().UtcDateTime,
            cancellationToken);
        return new ResultatPublicationAnnonce(result);
    }

    public Task<StatutRetraitAnnonce> WithdrawAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken)
    {
        ValidateIdentityAndBienId(identityUserId, bienId);
        return _repository.WithdrawAsync(
            identityUserId,
            bienId,
            cancellationToken);
    }

    private static ResultatCompletudeBrouillon EvaluateCompleteness(
        DonneesCompletudeBrouillon data)
    {

        var missing = new List<string>();

        AddIf(data.TypeBienId <= 0, ChampsCompletudeBrouillon.TypeBien);
        AddIf(
            data.TypeTransactionId <= 0,
            ChampsCompletudeBrouillon.TypeTransaction);
        AddIf(
            string.IsNullOrWhiteSpace(data.Titre),
            ChampsCompletudeBrouillon.Titre);
        AddIf(
            string.IsNullOrWhiteSpace(data.Description),
            ChampsCompletudeBrouillon.Description);
        AddIf(
            string.IsNullOrWhiteSpace(data.Rue),
            ChampsCompletudeBrouillon.Rue);
        AddIf(
            string.IsNullOrWhiteSpace(data.Numero),
            ChampsCompletudeBrouillon.Numero);
        AddIf(
            string.IsNullOrWhiteSpace(data.CodePostal),
            ChampsCompletudeBrouillon.CodePostal);
        AddIf(
            string.IsNullOrWhiteSpace(data.Localite),
            ChampsCompletudeBrouillon.Localite);
        AddIf(data.Prix is null or <= 0, ChampsCompletudeBrouillon.Prix);
        AddIf(
            (data.SurfaceHabitable is null or <= 0)
                && (data.SurfaceTerrain is null or <= 0),
            ChampsCompletudeBrouillon.Surface);
        bool pebMentionne = data.ConsommationEnergie is not null
            || !string.IsNullOrWhiteSpace(data.NumeroPeb)
            || !string.IsNullOrWhiteSpace(data.CheminPeb)
            || data.PebBienId is not null;
        AddIf(
            pebMentionne && data.TypeChauffageId is null,
            ChampsCompletudeBrouillon.TypeChauffage);
        bool emailValide = !string.IsNullOrWhiteSpace(data.EmailAnnonceur)
            && new EmailAddressAttribute().IsValid(data.EmailAnnonceur);
        bool telephoneValide = !string.IsNullOrWhiteSpace(data.TelephoneAnnonceur)
            && new PhoneAttribute().IsValid(data.TelephoneAnnonceur);
        AddIf(!emailValide && !telephoneValide, ChampsCompletudeBrouillon.Contact);
        AddIf(data.NombrePhotos <= 0, ChampsCompletudeBrouillon.Photos);

        return new ResultatCompletudeBrouillon(missing);

        void AddIf(bool condition, string field)
        {
            if (condition)
            {
                missing.Add(field);
            }
        }
    }

    private static void ValidateIdentityAndBienId(
        string identityUserId,
        int bienId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identityUserId);

        if (bienId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bienId));
        }
    }

    private static void ValidateOptionalIdentifier(int? id)
    {
        if (id is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id));
        }
    }

    private static void ValidatePositiveValue(decimal? value, string name)
    {
        if (value is <= 0)
        {
            throw new ArgumentOutOfRangeException(name);
        }
    }

    private static void ValidateNonNegativeValue(int? value, string name)
    {
        if (value is < 0)
        {
            throw new ArgumentOutOfRangeException(name);
        }
    }

    private static void ValidateNonNegativeValue(decimal? value, string name)
    {
        if (value is < 0)
        {
            throw new ArgumentOutOfRangeException(name);
        }
    }

    public Task<Bien> GetBienByIdAsync(int id, CancellationToken cancellationToken)
    {
        return _repository.GetBienByIdAsync(id,  cancellationToken);
    }

    public Task<IReadOnlyList<BienRechercheResume>> GetSimilarAsync(int id, CancellationToken cancellationToken, bool sameTransactionOnly = false, int? page = null) =>
        _repository.GetSimilarAsync(id, cancellationToken, sameTransactionOnly, page);

    public Task<Bien> GetPublishedBienByIdAsync(int id, CancellationToken cancellationToken)
    {
        return _repository.GetPublishedBienByIdAsync(id,  cancellationToken);
    }
    
    /// <summary>
    /// Recherche les biens disponibles.
    /// </summary>
    public Task<ResultatRechercheBiens> SearchAsync(CriteresRechercheBiens criteres, CancellationToken cancellationToken)
    {
        return _repository.SearchAsync(criteres, cancellationToken);
    }
}
