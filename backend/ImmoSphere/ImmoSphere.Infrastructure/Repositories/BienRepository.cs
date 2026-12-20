using System.Linq.Expressions;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Connectivity;
using ImmoSphere.Infrastructure.Mappers;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ImmoSphere.Infrastructure.Repositories;

public partial class BienRepository : IBienRepository
{
    private readonly ILogger<BienRepository> _logger;
    private readonly ApplicationDbContext _context;
    private readonly IPhotoStorage? _photoStorage;
    private readonly IBienAssetStorage? _assetStorage;

    public BienRepository(
        ApplicationDbContext context,
        ILogger<BienRepository> logger)
        : this(context, logger, null, null)
    {
    }

    public BienRepository(
        ApplicationDbContext context,
        ILogger<BienRepository> logger,
        IPhotoStorage? photoStorage)
        : this(context, logger, photoStorage, null)
    {
    }

    public BienRepository(
        ApplicationDbContext context,
        ILogger<BienRepository> logger,
        IPhotoStorage? photoStorage,
        IBienAssetStorage? assetStorage)
    {
        _logger = logger;
        _context = context;
        _photoStorage = photoStorage;
        _assetStorage = assetStorage;
    }

    public async Task<ResultatCreationBrouillonBien> CreateDraftAsync(
        string identityUserId,
        int typeBienId,
        int typeTransactionId,
        CancellationToken cancellationToken)
    {
        int? utilisateurId = await _context.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUserId == identityUserId)
            .Select(u => (int?)u.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (utilisateurId is null)
        {
            return new ResultatCreationBrouillonBien(
                StatutCreationBrouillonBien.UtilisateurIntrouvable);
        }

        bool typeBienExiste = await _context.TypesBien
            .AnyAsync(t => t.Id == typeBienId, cancellationToken);

        if (!typeBienExiste)
        {
            return new ResultatCreationBrouillonBien(
                StatutCreationBrouillonBien.TypeBienIntrouvable);
        }

        bool typeTransactionExiste = await _context.TypesTransaction
            .AnyAsync(t => t.Id == typeTransactionId, cancellationToken);

        if (!typeTransactionExiste)
        {
            return new ResultatCreationBrouillonBien(
                StatutCreationBrouillonBien.TypeTransactionIntrouvable);
        }

        var entity = new BienEntity
        {
            AnnonceurId = utilisateurId.Value,
            TypeBienId = typeBienId,
            TypeTransactionId = typeTransactionId,
            StatutPublication = StatutAnnonce.Brouillon,
            DatePublication = null
        };

        _context.Biens.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return new ResultatCreationBrouillonBien(
            StatutCreationBrouillonBien.Cree,
            entity.Id);
    }

    /// <summary>
    /// Récupère les données nécessaires pour vérifier le quota de création
    /// d’annonces de l’utilisateur ou de son agence.
    /// </summary>
    public async Task<DonneesQuotaCreationAnnonce?> GetCreationQuotaDataAsync(
        string identityUserId,
        DateOnly currentDate,
        CancellationToken cancellationToken)
    {
        var profile = await _context.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUserId == identityUserId)
            .Select(u => new { u.Id, u.AgenceId })
            .SingleOrDefaultAsync(cancellationToken);

        if (profile is null)
        {
            return null;
        }

        IQueryable<BienEntity> activeAdvertisements = _context.Biens
            .AsNoTracking()
            .Where(b => b.StatutPublication == StatutAnnonce.Brouillon
                || b.StatutPublication == StatutAnnonce.Publiee);

        activeAdvertisements = profile.AgenceId is int agencyId
            ? activeAdvertisements.Where(b => b.Annonceur.AgenceId == agencyId)
            : activeAdvertisements.Where(b => b.AnnonceurId == profile.Id);

        int activeCount = await activeAdvertisements.CountAsync(
            cancellationToken);

        string? subscriptionName = await _context.Souscriptions
            .AsNoTracking()
            .Where(s => s.UtilisateurId == profile.Id
                && s.StatutSouscription != null
                && s.StatutSouscription.Libelle == "Actif"
                && (s.DateDebut == null || s.DateDebut <= currentDate)
                && (s.DateFin == null || s.DateFin >= currentDate)
                && s.Abonnement != null)
            .OrderByDescending(s => s.DateFin)
            .Select(s => s.Abonnement!.Nom)
            .FirstOrDefaultAsync(cancellationToken);

        return new DonneesQuotaCreationAnnonce(
            profile.AgenceId is not null,
            activeCount,
            subscriptionName);
    }

    public async Task<IReadOnlyList<BrouillonBienResume>> GetMyDraftsAsync(
        string identityUserId,
        CancellationToken cancellationToken)
    {
        return await OwnedDrafts(identityUserId)
            .AsNoTracking()
            .OrderByDescending(b => b.Id)
            .Select(b => new BrouillonBienResume
            {
                Id = b.Id,
                Titre = b.Titre,
                TypeBienId = b.TypeBienId,
                TypeBien = b.TypeBien.Libelle,
                TypeTransactionId = b.TypeTransactionId,
                TypeTransaction = b.TypeTransaction.Libelle,
                Prix = b.Prix,
                Localite = b.Localite,
                ImagePrincipale = b.Images
                    .OrderBy(i => i.Ordre)
                    .Select(i => i.Chemin)
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);
    }

    public Task<BrouillonBienDetail?> GetDraftAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken)
    {
        return OwnedEditableListings(identityUserId)
            .AsNoTracking()
            .Where(b => b.Id == bienId)
            .Select(b => new BrouillonBienDetail
            {
                Id = b.Id,
                StatutPublication = b.StatutPublication,
                Titre = b.Titre,
                Description = b.Description,
                Rue = b.Rue,
                Numero = b.Numero,
                Boite = b.Boite,
                CodePostal = b.CodePostal,
                Localite = b.Localite,
                IdentifiantAdresseBest = b.IdentifiantAdresseBest,
                AdresseLatitude = b.AdresseLatitude,
                AdresseLongitude = b.AdresseLongitude,
                AnneeConstruction = b.AnneeConstr,
                ConsommationEnergie = b.ConsEnergie,
                NumeroPeb = b.NumPeb,
                CheminPeb = b.CheminPeb,
                Prix = b.Prix,
                Etage = b.Etage,
                SurfaceHabitable = b.SurfaceHab,
                SurfaceJardin = b.SurfaceJard,
                SurfaceTerrain = b.SurfaceTerrain,
                SurfaceTerrasse = b.SurfaceTerrasse,
                NombreChambres = b.NbChambres,
                NombreSallesDeBain = b.NbSdb,
                NombreToilettes = b.NbToilettes,
                NombreEtages = b.NbEtage,
                Garage = b.AGarage,
                Parking = b.AParking,
                Jardin = b.AJardin,
                Terrasse = b.ATerrasse,
                Balcon = b.ABalcon,
                Cave = b.ACave,
                Grenier = b.AGrenier,
                Ascenseur = b.AAscenseur,
                Piscine = b.APiscine,
                Cheminee = b.ACheminee,
                AdresseConfidentielle = b.EstAdresseConfidentielle,
                TypeBienId = b.TypeBienId,
                TypeTransactionId = b.TypeTransactionId,
                PebBienId = b.PebBienId,
                EtatId = b.EtatId,
                EtatVenteId = b.EtatVenteId,
                TypeConfigurationId = b.TypeConfigurationId,
                ProvinceId = b.ProvinceId,
                TypeChauffageId = b.TypeChauffageId
            })
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<StatutModificationBrouillonBien> UpdateDraftAsync(
        string identityUserId,
        int bienId,
        ModificationBrouillonBien modification,
        CancellationToken cancellationToken)
    {
        BienEntity? entity = await _context.Biens
            .Include(b => b.EtatVente)
            .SingleOrDefaultAsync(b => b.Id == bienId, cancellationToken);

        if (entity is null)
        {
            return StatutModificationBrouillonBien.Introuvable;
        }

        if (!await DroitsBienQuery.PeutGererBienAsync(_context, identityUserId, entity.AnnonceurId, cancellationToken))
        {
            return StatutModificationBrouillonBien.Interdit;
        }

        if (entity.EtatVente?.Libelle == EtatsCommerciauxBien.Vendu)
        {
            return StatutModificationBrouillonBien.BienVendu;
        }

        if (!await _context.TypesBien.AnyAsync(
                t => t.Id == modification.TypeBienId,
                cancellationToken))
        {
            return StatutModificationBrouillonBien.TypeBienIntrouvable;
        }

        if (!await _context.TypesTransaction.AnyAsync(
                t => t.Id == modification.TypeTransactionId,
                cancellationToken))
        {
            return StatutModificationBrouillonBien.TypeTransactionIntrouvable;
        }

        if (!await OptionalReferenceExistsAsync(
                _context.PebBiens,
                modification.PebBienId,
                cancellationToken))
        {
            return StatutModificationBrouillonBien.PebIntrouvable;
        }

        if (!await OptionalReferenceExistsAsync(
                _context.Etats,
                modification.EtatId,
                cancellationToken))
        {
            return StatutModificationBrouillonBien.EtatIntrouvable;
        }

        if (!await OptionalReferenceExistsAsync(
                _context.EtatsVente,
                modification.EtatVenteId,
                cancellationToken))
        {
            return StatutModificationBrouillonBien.EtatVenteIntrouvable;
        }

        if (!await OptionalReferenceExistsAsync(
                _context.TypesConfiguration,
                modification.TypeConfigurationId,
                cancellationToken))
        {
            return StatutModificationBrouillonBien.TypeConfigurationIntrouvable;
        }

        if (!await OptionalReferenceExistsAsync(
                _context.Provinces,
                modification.ProvinceId,
                cancellationToken))
        {
            return StatutModificationBrouillonBien.ProvinceIntrouvable;
        }

        if (!await OptionalReferenceExistsAsync(
                _context.TypesChauffage,
                modification.TypeChauffageId,
                cancellationToken))
        {
            return StatutModificationBrouillonBien.TypeChauffageIntrouvable;
        }

        bool adresseModifiee = (entity.Rue, entity.Numero, entity.Boite, entity.CodePostal, entity.Localite)
            != (modification.Rue, modification.Numero, modification.Boite, modification.CodePostal, modification.Localite);
        if (adresseModifiee)
        {
            entity.IdentifiantAdresseBest = null;
            entity.CodeInsCommune = null;
            entity.AdresseLatitude = null;
            entity.AdresseLongitude = null;
            var entree = _context.Entry(entity);
            entree.Property(b => b.Rue).IsModified = true;
            entree.Property(b => b.Numero).IsModified = true;
            entree.Property(b => b.Boite).IsModified = true;
            entree.Property(b => b.CodePostal).IsModified = true;
            entree.Property(b => b.Localite).IsModified = true;
            entree.Property(b => b.IdentifiantAdresseBest).IsModified = true;
            entree.Property(b => b.CodeInsCommune).IsModified = true;
            entree.Property(b => b.AdresseLatitude).IsModified = true;
            entree.Property(b => b.AdresseLongitude).IsModified = true;
        }

        entity.Titre = modification.Titre;
        entity.Description = modification.Description;
        entity.Rue = modification.Rue;
        entity.Numero = modification.Numero;
        entity.Boite = modification.Boite;
        entity.CodePostal = modification.CodePostal;
        entity.Localite = modification.Localite;
        entity.AnneeConstr = modification.AnneeConstruction;
        entity.ConsEnergie = modification.ConsommationEnergie;
        entity.NumPeb = modification.NumeroPeb;
        entity.Prix = modification.Prix;
        entity.Etage = modification.Etage;
        entity.SurfaceHab = modification.SurfaceHabitable;
        entity.SurfaceJard = modification.SurfaceJardin;
        entity.SurfaceTerrain = modification.SurfaceTerrain;
        entity.SurfaceTerrasse = modification.SurfaceTerrasse;
        entity.NbChambres = modification.NombreChambres;
        entity.NbSdb = modification.NombreSallesDeBain;
        entity.NbToilettes = modification.NombreToilettes;
        entity.NbEtage = modification.NombreEtages;
        entity.AGarage = modification.Garage;
        entity.AParking = modification.Parking;
        entity.AJardin = modification.Jardin;
        entity.ATerrasse = modification.Terrasse;
        entity.ABalcon = modification.Balcon;
        entity.ACave = modification.Cave;
        entity.AGrenier = modification.Grenier;
        entity.AAscenseur = modification.Ascenseur;
        entity.APiscine = modification.Piscine;
        entity.ACheminee = modification.Cheminee;
        entity.EstAdresseConfidentielle = modification.AdresseConfidentielle;
        entity.TypeBienId = modification.TypeBienId;
        entity.TypeTransactionId = modification.TypeTransactionId;
        entity.PebBienId = modification.PebBienId;
        entity.EtatId = modification.EtatId;
        entity.EtatVenteId = modification.EtatVenteId;
        entity.TypeConfigurationId = modification.TypeConfigurationId;
        entity.ProvinceId = modification.ProvinceId;
        entity.TypeChauffageId = modification.TypeChauffageId;

        StatutAnnonce statutPublication = entity.StatutPublication;
        if (adresseModifiee && _context.Database.IsRelational())
        {
            // L’UPDATE verrouille le bien avant de retirer les résultats de l’adresse précédente.
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            await _context.CouverturesInternetBiens.Where(c => c.BienId == bienId).ExecuteDeleteAsync(cancellationToken);
            statutPublication = await _context.Biens.Where(b => b.Id == bienId)
                .Select(b => b.StatutPublication).SingleAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        else
        {
            if (adresseModifiee)
            {
                var couverture = await _context.CouverturesInternetBiens
                    .Where(c => c.BienId == bienId).ToListAsync(cancellationToken);
                _context.CouverturesInternetBiens.RemoveRange(couverture);
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        if (await DroitsBienQuery.EstAdministrateurAsync(_context, identityUserId, cancellationToken))
        {
            int? agenceId = await _context.Utilisateurs
                .AsNoTracking()
                .Where(u => u.Id == entity.AnnonceurId)
                .Select(u => u.AgenceId)
                .SingleOrDefaultAsync(cancellationToken);

            _logger.LogInformation(
                "Annonce {BienId} modifiée par l'administrateur {AdminId} (agence {AgenceId}).",
                bienId,
                identityUserId,
                agenceId);
        }

        return adresseModifiee && statutPublication == StatutAnnonce.Publiee
            ? StatutModificationBrouillonBien.AdressePublieeModifiee
            : StatutModificationBrouillonBien.Modifie;
    }

    public Task<bool> DeleteDraftAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken) =>
        DeleteAsync(identityUserId, bienId, draftOnly: true, cancellationToken);

    public Task<bool> DeleteListingAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken) =>
        DeleteAsync(identityUserId, bienId, draftOnly: false, cancellationToken);

    private async Task<bool> DeleteAsync(
        string identityUserId,
        int bienId,
        bool draftOnly,
        CancellationToken cancellationToken)
    {
        BienEntity? entity = await _context.Biens
            .Include(b => b.Images)
            .Include(b => b.Vues360)
            .Include(b => b.DocumentsAdditionnels)
            .Include(b => b.RendezVous)
                .ThenInclude(r => r.DemandesModification)
            .Include(b => b.Disponibilites)
            .Include(b => b.Favoris)
            .Include(b => b.InformationsAnnexes)
            .SingleOrDefaultAsync(b => b.Id == bienId, cancellationToken);

        if (entity is null)
        {
            return false;
        }

        if (!await DroitsBienQuery.PeutGererBienAsync(_context, identityUserId, entity.AnnonceurId, cancellationToken))
        {
            throw new BienNonPossedeException();
        }

        if (draftOnly && entity.StatutPublication != StatutAnnonce.Brouillon)
        {
            return false;
        }

        if (await _context.Ventes.AnyAsync(vente => vente.BienId == bienId, cancellationToken))
        {
            throw new BienAvecVenteException();
        }

        _context.DemandesModificationRendezVous.RemoveRange(
            entity.RendezVous.SelectMany(rendezVous => rendezVous.DemandesModification).ToArray());
        _context.Images.RemoveRange(entity.Images);
        _context.Vues360.RemoveRange(entity.Vues360);
        _context.DocumentsAdditionnelsBiens.RemoveRange(entity.DocumentsAdditionnels);
        _context.RendezVous.RemoveRange(entity.RendezVous);
        _context.Disponibilites.RemoveRange(entity.Disponibilites);
        _context.Favoris.RemoveRange(entity.Favoris);
        _context.BiensInformationsAnnexes.RemoveRange(
            entity.InformationsAnnexes);
        _context.Biens.Remove(entity);

        string[] photoPaths = entity.Images
            .Select(image => image.Chemin)
            .Where(IsUploadedAsset)
            .ToArray();
        string[] assetPaths = entity.Vues360
            .Select(vue => vue.Chemin)
            .Concat(entity.DocumentsAdditionnels.Select(document => document.Chemin))
            .Append(entity.CheminPeb)
            .OfType<string>()
            .Where(IsUploadedAsset)
            .ToArray();
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }

        if (_photoStorage is not null)
        {
            foreach (string path in photoPaths)
            {
                try
                {
                    await _photoStorage.DeleteAsync(path, CancellationToken.None);
                }
                catch (Exception exception)
                    when (exception is IOException
                        or UnauthorizedAccessException)
                {
                    _logger.LogWarning(
                        exception,
                        "Impossible de supprimer le fichier photo {PhotoPath} du brouillon {BienId}.",
                        path,
                        bienId);
                }
            }
        }

        if (_assetStorage is not null)
        {
            foreach (string path in assetPaths)
            {
                try
                {
                    await _assetStorage.DeleteAsync(path, CancellationToken.None);
                }
                catch (Exception exception)
                    when (exception is IOException or UnauthorizedAccessException)
                {
                    _logger.LogWarning(exception, "Impossible de supprimer le média {MediaPath} du brouillon {BienId}.", path, bienId);
                }
            }
        }

        return true;
    }

    private static bool IsUploadedAsset(string path) =>
        path.StartsWith('/') && !path.StartsWith("//", StringComparison.Ordinal)
        && !path.StartsWith("/images/properties/demo/", StringComparison.OrdinalIgnoreCase);

    public Task<DonneesCompletudeBrouillon?> GetDraftCompletenessDataAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken)
    {
        return OwnedEditableListings(identityUserId)
            .AsNoTracking()
            .Where(b => b.Id == bienId)
            .Select(b => new DonneesCompletudeBrouillon
            {
                TypeBienId = b.TypeBienId,
                TypeTransactionId = b.TypeTransactionId,
                Titre = b.Titre,
                Description = b.Description,
                Rue = b.Rue,
                Numero = b.Numero,
                CodePostal = b.CodePostal,
                Localite = b.Localite,
                Prix = b.Prix,
                SurfaceHabitable = b.SurfaceHab,
                SurfaceTerrain = b.SurfaceTerrain,
                ConsommationEnergie = b.ConsEnergie,
                NumeroPeb = b.NumPeb,
                CheminPeb = b.CheminPeb,
                PebBienId = b.PebBienId,
                TypeChauffageId = b.TypeChauffageId,
                EmailAnnonceur = b.Annonceur.IdentityUser.Email,
                TelephoneAnnonceur = b.Annonceur.Telephone,
                NombrePhotos = b.Images.Count
            })
            .SingleOrDefaultAsync(cancellationToken);
    }

    public Task<DonneesCompletudeBrouillon?>
        GetPublicationCompletenessDataAsync(
            string identityUserId,
            int bienId,
            CancellationToken cancellationToken)
    {
        return OwnedEditableListings(identityUserId)
            .AsNoTracking()
            .Where(b => b.Id == bienId
                && (b.StatutPublication == StatutAnnonce.Brouillon
                    || b.StatutPublication == StatutAnnonce.Retiree))
            .Select(b => new DonneesCompletudeBrouillon
            {
                TypeBienId = b.TypeBienId,
                TypeTransactionId = b.TypeTransactionId,
                Titre = b.Titre,
                Description = b.Description,
                Rue = b.Rue,
                Numero = b.Numero,
                CodePostal = b.CodePostal,
                Localite = b.Localite,
                Prix = b.Prix,
                SurfaceHabitable = b.SurfaceHab,
                SurfaceTerrain = b.SurfaceTerrain,
                ConsommationEnergie = b.ConsEnergie,
                NumeroPeb = b.NumPeb,
                CheminPeb = b.CheminPeb,
                PebBienId = b.PebBienId,
                TypeChauffageId = b.TypeChauffageId,
                EmailAnnonceur = b.Annonceur.IdentityUser.Email,
                TelephoneAnnonceur = b.Annonceur.Telephone,
                NombrePhotos = b.Images.Count
            })
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<StatutPublicationAnnonce> PublishAsync(
        string identityUserId,
        int bienId,
        DateTime publicationDateUtc,
        CancellationToken cancellationToken)
    {
        BienEntity? entity = await _context.Biens
            .Include(b => b.EtatVente)
            .Where(b => b.Id == bienId)
            .SingleOrDefaultAsync(cancellationToken);

        if (entity is null)
        {
            return StatutPublicationAnnonce.Introuvable;
        }

        if (!await DroitsBienQuery.PeutGererBienAsync(_context, identityUserId, entity.AnnonceurId, cancellationToken))
        {
            return StatutPublicationAnnonce.Interdit;
        }

        if (entity.StatutPublication == StatutAnnonce.RetireeParModeration)
        {
            return StatutPublicationAnnonce.RetireeParModeration;
        }

        if (entity.EtatVente?.Libelle == EtatsCommerciauxBien.Vendu
            || entity.StatutPublication is not StatutAnnonce.Brouillon
                and not StatutAnnonce.Retiree)
        {
            return StatutPublicationAnnonce.EtatInvalide;
        }

        entity.StatutPublication = StatutAnnonce.Publiee;
        entity.DatePublication = publicationDateUtc;
        await _context.SaveChangesAsync(cancellationToken);
        return StatutPublicationAnnonce.Publiee;
    }

    public async Task<StatutRetraitAnnonce> WithdrawAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken)
    {
        BienEntity? entity = await _context.Biens
            .Include(b => b.EtatVente)
            .Where(b => b.Id == bienId)
            .SingleOrDefaultAsync(cancellationToken);

        if (entity is null)
        {
            return StatutRetraitAnnonce.Introuvable;
        }

        if (!await DroitsBienQuery.PeutGererBienAsync(_context, identityUserId, entity.AnnonceurId, cancellationToken))
        {
            return StatutRetraitAnnonce.Interdit;
        }

        if (entity.EtatVente?.Libelle == EtatsCommerciauxBien.Vendu
            || entity.StatutPublication != StatutAnnonce.Publiee)
        {
            return StatutRetraitAnnonce.EtatInvalide;
        }

        entity.StatutPublication = StatutAnnonce.Retiree;
        await _context.SaveChangesAsync(cancellationToken);
        return StatutRetraitAnnonce.Retiree;
    }

    private IQueryable<BienEntity> OwnedDrafts(string identityUserId)
    {
        return _context.Biens.Where(b =>
            b.StatutPublication == StatutAnnonce.Brouillon
            && b.Annonceur.IdentityUserId == identityUserId);
    }

    private IQueryable<BienEntity> OwnedEditableListings(string identityUserId) =>
        DroitsBienQuery.BiensGerables(_context, identityUserId);

    private static Task<bool> OptionalReferenceExistsAsync<TEntity>(
        DbSet<TEntity> set,
        int? id,
        CancellationToken cancellationToken)
        where TEntity : class
    {
        if (id is null)
        {
            return Task.FromResult(true);
        }

        return set.AnyAsync(
            entity => EF.Property<int>(entity, "Id") == id.Value,
            cancellationToken);
    }

    public async Task<Bien> GetBienByIdAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await BuildBienDetailQuery()
            .FirstOrDefaultAsync(
                b => b.Id == id,
                cancellationToken);

        if (entity == null)
        {
            throw new KeyNotFoundException(
                $"Le bien avec l'ID {id} n'existe pas.");
        }

        return BienMapper.BienToDomain(entity);
    }

    public async Task<Bien> GetPublishedBienByIdAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await BuildBienDetailQuery()
            .Include(b => b.CouverturesInternet.Where(couverture =>
                couverture.Statut == BienCouvertureInternetEntity.StatutCouvertureDetectee
                && (couverture.DescendantMinMbps != null || couverture.DescendantMaxMbps != null
                    || couverture.MontantMinMbps != null || couverture.MontantMaxMbps != null)))
            .FirstOrDefaultAsync(
                b => b.Id == id
                    && b.StatutPublication == StatutAnnonce.Publiee,
                cancellationToken);

        if (entity == null)
        {
            throw new KeyNotFoundException(
                $"Le bien avec l'ID {id} n'existe pas.");
        }

        return BienMapper.BienToDomain(entity);
    }
    
    // ==========================================
    // RECHERCHE DES BIENS
    // ==========================================
    
    public async Task<IReadOnlyList<BienRechercheResume>> GetMyFavoritesAsync(
        string identityUserId,
        CancellationToken cancellationToken,
        bool withoutActiveNotaryAssociation = false)
    {
        int? utilisateurId = await _context.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUserId == identityUserId)
            .Select(u => (int?)u.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (utilisateurId is null)
        {
            throw new UnauthorizedAccessException(
                "Aucun profil utilisateur associé à ce compte.");
        }

        var favoris = _context.Favoris
            .AsNoTracking()
            .Where(f => f.UtilisateurId == utilisateurId.Value);

        var query = _context.Biens
            .AsNoTracking()
            .Where(b => b.StatutPublication == StatutAnnonce.Publiee);

        if (withoutActiveNotaryAssociation)
        {
            query = query.Where(b => !_context.NotaryAssociations.Any(a =>
                a.UtilisateurId == utilisateurId.Value &&
                a.BienId == b.Id &&
                (a.StatusId == NotaryAssociationStatuses.Pending ||
                 a.StatusId == NotaryAssociationStatuses.Accepted)));
        }

        var orderedFavorites =
            from favori in favoris
            join bien in query on favori.BienId equals bien.Id
            orderby favori.DateAjoutUtc.HasValue descending,
                favori.DateAjoutUtc descending,
                bien.Id ascending
            select bien;

        return await orderedFavorites
            .Select(ToSearchResume)
            .ToListAsync(cancellationToken);
    }

    public async Task<ResultatRechercheBiens> SearchAsync(
        CriteresRechercheBiens criteres,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(criteres);

        // On ne recherche que les annonces publiées et non vendues.
        IQueryable<BienEntity> query = _context.Biens
            .AsNoTracking()
            .Where(b =>
                b.StatutPublication == StatutAnnonce.Publiee
                && (b.EtatVente == null || b.EtatVente.Libelle != EtatsCommerciauxBien.Vendu));

        // Application des filtres
        query = ApplyFilters(query, criteres);

        // Nombre total avant pagination
        int total = await query.CountAsync(cancellationToken);

        // Application du tri
        query = ApplySorting(query, criteres.Tri);

        // Pagination sécurisée
        int page = Math.Max(1, criteres.Page);
        int taillePage = Math.Clamp(criteres.TaillePage, 1, 50);

        long offset = ((long)page - 1) * taillePage;

        List<BienRechercheResume> biens;

        if (offset > int.MaxValue)
        {
            biens = new List<BienRechercheResume>();
        }
        else
        {
            biens = await query
                .Skip((int)offset)
                .Take(taillePage)
                .Select(ToSearchResume)
                .ToListAsync(cancellationToken);
        }

        return new ResultatRechercheBiens
        {
            Biens = biens,
            Total = total,
            Page = page,
            TaillePage = taillePage
        };
    }

    private static readonly Expression<Func<BienEntity, BienRechercheResume>> ToSearchResume =
        b => new BienRechercheResume
        {
            Id = b.Id,

            Titre = b.Titre ?? string.Empty,
            Description = b.Description,
            Prix = b.Prix,

            CodePostal = b.CodePostal ?? string.Empty,
            Localite = b.Localite ?? string.Empty,

            Province = b.Province != null
                ? b.Province.Libelle
                : null,

            AdresseConfidentielle =
                b.EstAdresseConfidentielle == true,
            Position = PositionBien.DepuisCoordonnees(
                b.EstAdresseConfidentielle == true ? null : b.AdresseLatitude,
                b.EstAdresseConfidentielle == true ? null : b.AdresseLongitude),
            PositionApproximative = ReferentielCommunes.TrouverPosition(b.CodeInsCommune, b.Localite, b.CodePostal),
            Region = ReferentielCommunes.TrouverRegion(b.CodeInsCommune, b.Localite, b.CodePostal),

            TypeBien = b.TypeBien != null
                ? b.TypeBien.Libelle
                : string.Empty,

            TypeTransaction = b.TypeTransaction != null
                ? b.TypeTransaction.Libelle
                : string.Empty,

            EtatVente = b.EtatVente != null
                ? b.EtatVente.Libelle
                : null,

            Peb = b.PebBien != null
                ? b.PebBien.Libelle
                : null,
            ConsommationEnergie = b.ConsEnergie,

            SurfaceHabitable = b.SurfaceHab,
            SurfaceTerrain = b.SurfaceTerrain,
            NombreChambres = b.NbChambres,
            NombreSallesDeBain = b.NbSdb,

            ImagePrincipale = b.Images
                .OrderBy(i => i.Ordre)
                .ThenBy(i => i.Id)
                .Select(i => i.Chemin)
                .FirstOrDefault(),

            NombrePhotos = b.Images.Count()
        };

    // ==========================================
    // FILTRES
    // ==========================================

    private static IQueryable<BienEntity> ApplyFilters(
        IQueryable<BienEntity> query,
        CriteresRechercheBiens c)
    {
        // Recherche globale : titre, description et ville
        string recherche = RechercheTexte.Normaliser(c.Recherche);

        if (recherche.Length > 0)
        {
            query = ApplyTextFilter(
                query,
                recherche,
                nameof(BienEntity.Titre),
                nameof(BienEntity.Description),
                nameof(BienEntity.Localite)
            );
        }

        // Ville
        string localite = RechercheTexte.Normaliser(c.Localite);

        if (localite.Length > 0)
        {
            query = ApplyTextFilter(
                query,
                localite,
                nameof(BienEntity.Localite)
            );
        }

        // Code postal
        if (!string.IsNullOrWhiteSpace(c.CodePostal))
        {
            string codePostal = c.CodePostal.Trim();

            query = query.Where(b =>
                b.CodePostal == codePostal);
        }

        // Tables de référence
        if (c.ProvinceId is int provinceId)
            query = query.Where(b => b.ProvinceId == provinceId);

        if (c.TypeTransactionId is int transactionId)
            query = query.Where(b => b.TypeTransactionId == transactionId);

        if (c.TypeBienId is int typeBienId)
            query = query.Where(b => b.TypeBienId == typeBienId);

        if (c.PebBienId is int pebId)
            query = query.Where(b => b.PebBienId == pebId);

        if (c.EtatId is int etatId)
            query = query.Where(b => b.EtatId == etatId);

        // Prix
        if (c.PrixMin is decimal prixMin)
            query = query.Where(b => b.Prix >= prixMin);

        if (c.PrixMax is decimal prixMax)
            query = query.Where(b => b.Prix <= prixMax);

        // Superficie
        if (c.SurfaceMin is decimal surfaceMin)
            query = query.Where(b => b.SurfaceHab >= surfaceMin);

        if (c.SurfaceMax is decimal surfaceMax)
            query = query.Where(b => b.SurfaceHab <= surfaceMax);

        if (c.DebitInternetMinMbps is decimal debitMinimum)
        {
            query = query.Where(b => b.CouverturesInternet.Any(couverture =>
                couverture.Statut == BienCouvertureInternetEntity.StatutCouvertureDetectee
                && couverture.DescendantMinMbps >= debitMinimum));
        }

        // Pièces
        if (c.NbChambresMin is int chambres)
            query = query.Where(b => b.NbChambres >= chambres);

        if (c.NbSdbMin is int sallesDeBain)
            query = query.Where(b => b.NbSdb >= sallesDeBain);

        // Équipements
        if (c.Garage is bool garage)
            query = query.Where(b => b.AGarage == garage);

        if (c.Parking is bool parking)
            query = query.Where(b => b.AParking == parking);

        if (c.Jardin is bool jardin)
            query = query.Where(b => b.AJardin == jardin);

        if (c.Terrasse is bool terrasse)
            query = query.Where(b => b.ATerrasse == terrasse);

        if (c.Balcon is bool balcon)
            query = query.Where(b => b.ABalcon == balcon);

        if (c.Ascenseur is bool ascenseur)
            query = query.Where(b => b.AAscenseur == ascenseur);

        if (c.Piscine is bool piscine)
            query = query.Where(b => b.APiscine == piscine);

        return query;
    }

    // ==========================================
    // RECHERCHE TEXTUELLE
    // ==========================================

    private static IQueryable<BienEntity> ApplyTextFilter(
        IQueryable<BienEntity> query,
        string recherche,
        params string[] champs)
    {
        var parametre = Expression.Parameter(
            typeof(BienEntity),
            "b"
        );

        Expression? condition = null;

        foreach (string champ in champs)
        {
            Expression propriete = Expression.Property(
                parametre,
                champ
            );

            Expression contient = RechercheTexte.Contient(
                propriete,
                recherche
            );

            condition = condition == null
                ? contient
                : Expression.OrElse(condition, contient);
        }

        if (condition == null)
            return query;

        var filtre = Expression.Lambda<Func<BienEntity, bool>>(
            condition,
            parametre
        );

        return query.Where(filtre);
    }

    // ==========================================
    // TRI
    // ==========================================

    private static IQueryable<BienEntity> ApplySorting(
        IQueryable<BienEntity> query,
        string tri)
    {
        return tri switch
        {
            "prix-asc" => query
                .OrderBy(b => b.Prix == null)
                .ThenBy(b => b.Prix)
                .ThenBy(b => b.Id),

            "prix-desc" => query
                .OrderBy(b => b.Prix == null)
                .ThenByDescending(b => b.Prix)
                .ThenBy(b => b.Id),

            "surface-desc" => query
                .OrderBy(b => b.SurfaceHab == null)
                .ThenByDescending(b => b.SurfaceHab)
                .ThenBy(b => b.Id),

            // Le contrat API conserve la valeur "id-desc" pour le tri "Plus récentes".
            _ => query
                .OrderByDescending(b => b.DatePublication)
                .ThenByDescending(b => b.Id)
        };
    }

    private IQueryable<BienEntity> BuildBienDetailQuery()
    {
        return _context.Biens
            .AsNoTracking()

            // Annonceur du bien
            .Include(b => b.Annonceur)
            .ThenInclude(utilisateur => utilisateur.IdentityUser)
            .Include(b => b.Annonceur)
            .ThenInclude(utilisateur => utilisateur.Agence)

            // Tables de référence
            .Include(b => b.TypeBien)
            .Include(b => b.PebBien)
            .Include(b => b.TypeTransaction)
            .Include(b => b.Etat)
            .Include(b => b.EtatVente)
            .Include(b => b.TypeConfiguration)
            .Include(b => b.Province)
            .Include(b => b.TypeChauffage)

            // Images publiques, dans l'ordre de la galerie
            .Include(b => b.Images.OrderBy(image => image.Ordre))

            // Panoramas publics, dans l'ordre de la visite 360°
            .Include(b => b.Vues360.OrderBy(vue => vue.Ordre))

            // Documents publics, dans l'ordre choisi lors de la publication
            .Include(b => b.DocumentsAdditionnels.OrderBy(document => document.Ordre))

            // Rendez-vous et leur statut
            .Include(b => b.RendezVous)
            .ThenInclude(r => r.StatutRendezVous)

            // Disponibilités et leur statut
            .Include(b => b.Disponibilites)
            .ThenInclude(d => d.StatutDisponibilite)

            // Informations annexes et leurs libellés
            .Include(b => b.InformationsAnnexes)
            .ThenInclude(i => i.InformationAnnexe)

            // Favoris
            .Include(b => b.Favoris)
            .AsSplitQuery();
    }
}
