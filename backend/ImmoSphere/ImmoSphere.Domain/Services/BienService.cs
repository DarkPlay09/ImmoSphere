using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

public class BienService : IBienService
{
    private IBienRepository _repository;

    public BienService(IBienRepository repository)
    {
        _repository = repository;
    }

    public Task<ResultatCreationBrouillonBien> CreateDraftAsync(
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

        return _repository.CreateDraftAsync(
            identityUserId,
            typeBienId,
            typeTransactionId,
            cancellationToken);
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

        ValidateNonNegativeValue(
            modification.ConsommationEnergie,
            nameof(modification.ConsommationEnergie));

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
