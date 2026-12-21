using System.Globalization;
using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Accès aux données pour la vue administrateur « Toutes les annonces » (KAN-450).
/// Filtrage, tri par date décroissante et pagination côté base ; projection sans N+1 ni suivi EF.
/// </summary>
public sealed class AnnoncesAdminRepository : IAnnoncesAdminRepository
{
    private readonly ApplicationDbContext _db;

    public AnnoncesAdminRepository(ApplicationDbContext db) => _db = db;

    public async Task<PageAnnoncesAdmin> ListAsync(
        RechercheAnnoncesAdmin recherche,
        CancellationToken cancellationToken = default)
    {
        var query = ConstruireRequeteFiltree(recherche);

        int total = await query.CountAsync(cancellationToken);
        int totalPages = total == 0 ? 1 : (int)Math.Ceiling(total / (double)recherche.TaillePage);
        int skip = (recherche.Page - 1) * recherche.TaillePage;

        var lignes = await query
            .OrderByDescending(b => b.DatePublication ?? DateTime.MinValue)
            .ThenByDescending(b => b.Id)
            .Skip(skip)
            .Take(recherche.TaillePage)
            .Select(b => new
            {
                b.Id,
                Titre = b.Titre ?? string.Empty,
                b.Localite,
                b.CodePostal,
                b.Prix,
                ImageUrl = b.Images.OrderBy(i => i.Ordre).ThenBy(i => i.Id).Select(i => i.Chemin).FirstOrDefault(),
                AgenceId = b.Annonceur.AgenceId,
                AgenceNom = b.Annonceur.Agence != null ? b.Annonceur.Agence.Nom : null,
                AnnonceurPrenom = b.Annonceur.Prenom,
                AnnonceurNom = b.Annonceur.Nom,
                b.StatutPublication,
                EtatVente = b.EtatVente != null ? b.EtatVente.Libelle : null,
                b.DatePublication,
                NombreSignalements = _db.SignalementsBiens.Count(s => s.BienId == b.Id),
            })
            .ToListAsync(cancellationToken);

        var agences = await _db.Agences
            .AsNoTracking()
            .OrderBy(a => a.Nom)
            .Select(a => new OptionAgenceAdmin(a.Id, a.Nom))
            .ToListAsync(cancellationToken);

        var elements = lignes.Select(x =>
        {
            bool estAgence = !string.IsNullOrWhiteSpace(x.AgenceNom);
            string annonceurNom = estAgence ? x.AgenceNom! : $"{x.AnnonceurPrenom} {x.AnnonceurNom}".Trim();
            return new AnnonceAdminResume(
                x.Id,
                ModerationAnnoncesRepository.FormaterReference(x.Id),
                x.Titre,
                x.Localite,
                x.CodePostal,
                x.ImageUrl,
                x.Prix,
                annonceurNom,
                x.AgenceId,
                x.AgenceNom,
                estAgence ? TypeAnnonceurModeration.Agence : TypeAnnonceurModeration.Particulier,
                ResoudreCodeEtat(x.StatutPublication, x.EtatVente),
                x.DatePublication.HasValue ? ToUtcOffset(x.DatePublication.Value) : null,
                x.NombreSignalements);
        }).ToList();

        return new PageAnnoncesAdmin(elements, total, recherche.Page, recherche.TaillePage, totalPages, agences);
    }

    private IQueryable<BienEntity> ConstruireRequeteFiltree(RechercheAnnoncesAdmin recherche)
    {
        var query = _db.Biens
            .AsNoTracking()
            .Where(b => b.StatutPublication != StatutAnnonce.RetireeParModeration);

        if (!string.IsNullOrEmpty(recherche.Texte))
        {
            string motif = recherche.Texte.ToLower();
            int? referenceId = ExtraireReferenceId(motif);
            query = query.Where(b =>
                (b.Titre != null && b.Titre.ToLower().Contains(motif))
                || (b.Localite != null && b.Localite.ToLower().Contains(motif))
                || (b.Annonceur.Agence != null && b.Annonceur.Agence.Nom.ToLower().Contains(motif))
                || (b.Annonceur.Prenom + " " + b.Annonceur.Nom).ToLower().Contains(motif)
                || (referenceId.HasValue && b.Id == referenceId.Value));
        }

        if (recherche.AgenceId is int agenceId)
        {
            query = query.Where(b => b.Annonceur.AgenceId == agenceId);
        }

        query = AppliquerFiltreEtat(query, recherche.Etat);
        query = AppliquerFiltreSignalement(query, recherche.Signalement);
        return query;
    }

    private static IQueryable<BienEntity> AppliquerFiltreEtat(IQueryable<BienEntity> query, FiltreEtatAnnonceAdmin etat) =>
        etat switch
        {
            FiltreEtatAnnonceAdmin.Publiee => query.Where(b =>
                b.StatutPublication == StatutAnnonce.Publiee
                && (b.EtatVente == null
                    || (b.EtatVente.Libelle != EtatsCommerciauxBien.Vendu
                        && b.EtatVente.Libelle != EtatsCommerciauxBien.Loue
                        && b.EtatVente.Libelle != EtatsCommerciauxBien.SousOption
                        && b.EtatVente.Libelle != RegleAbonnementAgence.EtatVenteArchive))),
            FiltreEtatAnnonceAdmin.Brouillon => query.Where(b => b.StatutPublication == StatutAnnonce.Brouillon),
            FiltreEtatAnnonceAdmin.SousOption => query.Where(b =>
                b.StatutPublication == StatutAnnonce.Publiee
                && b.EtatVente != null
                && b.EtatVente.Libelle == EtatsCommerciauxBien.SousOption),
            FiltreEtatAnnonceAdmin.Vendu => query.Where(b =>
                b.StatutPublication == StatutAnnonce.Publiee
                && b.EtatVente != null
                && b.EtatVente.Libelle == EtatsCommerciauxBien.Vendu),
            FiltreEtatAnnonceAdmin.Loue => query.Where(b =>
                b.StatutPublication == StatutAnnonce.Publiee
                && b.EtatVente != null
                && b.EtatVente.Libelle == EtatsCommerciauxBien.Loue),
            FiltreEtatAnnonceAdmin.Archive => query.Where(b =>
                b.StatutPublication == StatutAnnonce.Publiee
                && b.EtatVente != null
                && b.EtatVente.Libelle == RegleAbonnementAgence.EtatVenteArchive),
            FiltreEtatAnnonceAdmin.Retiree => query.Where(b => b.StatutPublication == StatutAnnonce.Retiree),
            _ => query,
        };

    private IQueryable<BienEntity> AppliquerFiltreSignalement(
        IQueryable<BienEntity> query,
        FiltreSignalementAnnonce signalement) =>
        signalement switch
        {
            FiltreSignalementAnnonce.Signalees => query.Where(b => _db.SignalementsBiens.Any(s => s.BienId == b.Id)),
            FiltreSignalementAnnonce.NonSignalees => query.Where(b => !_db.SignalementsBiens.Any(s => s.BienId == b.Id)),
            _ => query,
        };

    private static string ResoudreCodeEtat(StatutAnnonce statut, string? etatVente) =>
        statut switch
        {
            StatutAnnonce.Brouillon => ReglesAnnoncesAdmin.CodeEtatBrouillon,
            StatutAnnonce.Retiree => ReglesAnnoncesAdmin.CodeEtatRetiree,
            StatutAnnonce.RetireeParModeration => ReglesAnnoncesAdmin.CodeEtatRetireeModeration,
            _ => etatVente switch
            {
                EtatsCommerciauxBien.Vendu => ReglesAnnoncesAdmin.CodeEtatVendu,
                EtatsCommerciauxBien.Loue => ReglesAnnoncesAdmin.CodeEtatLoue,
                EtatsCommerciauxBien.SousOption => ReglesAnnoncesAdmin.CodeEtatSousOption,
                RegleAbonnementAgence.EtatVenteArchive => ReglesAnnoncesAdmin.CodeEtatArchive,
                _ => ReglesAnnoncesAdmin.CodeEtatPubliee,
            },
        };

    private static int? ExtraireReferenceId(string motif)
    {
        if (!motif.StartsWith("an-", StringComparison.Ordinal))
        {
            return null;
        }

        return int.TryParse(motif[3..], NumberStyles.None, CultureInfo.InvariantCulture, out int id) && id > 0
            ? id
            : null;
    }

    private static DateTimeOffset ToUtcOffset(DateTime dt) =>
        new(DateTime.SpecifyKind(dt, DateTimeKind.Utc));
}
