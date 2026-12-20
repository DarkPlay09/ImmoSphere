using System.Data;
using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>Accès aux données pour la modération des annonces signalées (UC 33).</summary>
public sealed class ModerationAnnoncesRepository : IModerationAnnoncesRepository
{
    private readonly ApplicationDbContext _db;

    public ModerationAnnoncesRepository(ApplicationDbContext db) => _db = db;

    public async Task<PageAnnoncesSignalees> ListAsync(
        RechercheAnnoncesSignalees recherche,
        CancellationToken cancellationToken = default)
    {
        var aExaminerQuery = _db.Biens.AsNoTracking()
            .Where(b => b.StatutPublication != StatutAnnonce.RetireeParModeration
                && _db.SignalementsBiens.Any(s =>
                    s.BienId == b.Id && s.Statut == ReglesModerationAdmin.StatutSignalementEnAttente));

        var retireesQuery = _db.Biens.AsNoTracking()
            .Where(b => b.StatutPublication == StatutAnnonce.RetireeParModeration);

        int nbAExaminer = await aExaminerQuery.CountAsync(cancellationToken);
        int nbRetirees = await retireesQuery.CountAsync(cancellationToken);
        var compteurs = new CompteursAnnoncesSignalees(nbAExaminer, nbRetirees);

        var source = recherche.Statut == StatutAnnonceModeration.AExaminer ? aExaminerQuery : retireesQuery;
        if (!string.IsNullOrEmpty(recherche.Texte))
        {
            string motif = recherche.Texte.ToLower();
            source = source.Where(b =>
                (b.Titre != null && b.Titre.ToLower().Contains(motif))
                || (b.Localite != null && b.Localite.ToLower().Contains(motif))
                || (b.Annonceur.Agence != null && b.Annonceur.Agence.Nom.ToLower().Contains(motif))
                || (b.Annonceur.Prenom + " " + b.Annonceur.Nom).ToLower().Contains(motif)
                || ("an-" + b.Id).Contains(motif));
        }

        int total = await source.CountAsync(cancellationToken);
        int totalPages = total == 0 ? 1 : (int)Math.Ceiling(total / (double)recherche.TaillePage);
        int skip = (recherche.Page - 1) * recherche.TaillePage;

        bool enAttente = recherche.Statut == StatutAnnonceModeration.AExaminer;
        var lignes = await source
            .Select(b => new
            {
                b.Id,
                Titre = b.Titre ?? string.Empty,
                b.Localite,
                b.CodePostal,
                b.Prix,
                ImageUrl = b.Images.OrderBy(i => i.Ordre).ThenBy(i => i.Id).Select(i => i.Chemin).FirstOrDefault(),
                AgenceNom = b.Annonceur.Agence != null ? b.Annonceur.Agence.Nom : null,
                AnnonceurPrenom = b.Annonceur.Prenom,
                AnnonceurNom = b.Annonceur.Nom,
                b.StatutPublication,
                NbSignalements = _db.SignalementsBiens.Count(s =>
                    s.BienId == b.Id && (!enAttente || s.Statut == ReglesModerationAdmin.StatutSignalementEnAttente)),
                DernierSignalement = _db.SignalementsBiens
                    .Where(s => s.BienId == b.Id && (!enAttente || s.Statut == ReglesModerationAdmin.StatutSignalementEnAttente))
                    .OrderByDescending(s => s.DateSignalement)
                    .Select(s => new { s.Motif, s.DateSignalement })
                    .FirstOrDefault(),
                Decision = _db.SignalementsBiens
                    .Where(s => s.BienId == b.Id && s.MotifDecision != null && s.DateTraitementUtc != null)
                    .OrderByDescending(s => s.DateTraitementUtc)
                    .Select(s => new { s.MotifDecision, s.DateTraitementUtc })
                    .FirstOrDefault(),
            })
            .OrderByDescending(x => x.DernierSignalement != null ? x.DernierSignalement.DateSignalement : DateTime.MinValue)
            .ThenByDescending(x => x.Id)
            .Skip(skip)
            .Take(recherche.TaillePage)
            .ToListAsync(cancellationToken);

        var elements = lignes.Select(x =>
        {
            var estAgence = !string.IsNullOrWhiteSpace(x.AgenceNom);
            string nomAnnonceur = estAgence ? x.AgenceNom! : $"{x.AnnonceurPrenom} {x.AnnonceurNom}".Trim();
            var dateDernier = x.DernierSignalement?.DateSignalement ?? x.Decision?.DateTraitementUtc ?? DateTime.UtcNow;
            var decision = x.Decision is not null
                ? new DecisionModeration(x.Decision.MotifDecision!, ToUtcOffset(x.Decision.DateTraitementUtc!.Value))
                : null;
            return new AnnonceSignaleeResume(
                x.Id,
                FormaterReference(x.Id),
                x.Titre,
                x.Localite,
                x.CodePostal,
                x.ImageUrl,
                x.Prix,
                nomAnnonceur,
                estAgence ? TypeAnnonceurModeration.Agence : TypeAnnonceurModeration.Particulier,
                x.DernierSignalement?.Motif ?? "OTHER",
                x.NbSignalements,
                ReglesModerationAdmin.EvaluerPriorite(x.NbSignalements),
                ToUtcOffset(dateDernier),
                x.StatutPublication == StatutAnnonce.RetireeParModeration
                    ? StatutAnnonceModeration.Retiree
                    : StatutAnnonceModeration.AExaminer,
                decision);
        }).ToList();

        return new PageAnnoncesSignalees(elements, total, recherche.Page, recherche.TaillePage, totalPages, compteurs);
    }

    public async Task<AnnonceSignaleeDetail?> GetDetailAsync(int bienId, CancellationToken cancellationToken = default)
    {
        var bien = await _db.Biens.AsNoTracking()
            .Where(b => b.Id == bienId)
            .Select(b => new
            {
                b.Id,
                Titre = b.Titre ?? string.Empty,
                b.Description,
                b.Localite,
                b.CodePostal,
                TypeBien = b.TypeBien != null ? b.TypeBien.Libelle : null,
                TypeTransaction = b.TypeTransaction != null ? b.TypeTransaction.Libelle : null,
                b.Prix,
                ImageUrl = b.Images.OrderBy(i => i.Ordre).ThenBy(i => i.Id).Select(i => i.Chemin).FirstOrDefault(),
                AgenceNom = b.Annonceur.Agence != null ? b.Annonceur.Agence.Nom : null,
                AnnonceurPrenom = b.Annonceur.Prenom,
                AnnonceurNom = b.Annonceur.Nom,
                AnnonceurEmail = b.Annonceur.IdentityUser.Email ?? string.Empty,
                b.StatutPublication,
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (bien is null) return null;

        var signalements = await _db.SignalementsBiens.AsNoTracking()
            .Where(s => s.BienId == bienId)
            .OrderByDescending(s => s.DateSignalement)
            .ToListAsync(cancellationToken);

        var derniereDecision = signalements
            .Where(s => s.MotifDecision is not null && s.DateTraitementUtc.HasValue)
            .OrderByDescending(s => s.DateTraitementUtc)
            .FirstOrDefault();

        int nbEnAttente = signalements.Count(s => s.Statut == ReglesModerationAdmin.StatutSignalementEnAttente);
        int nbPriorite = bien.StatutPublication == StatutAnnonce.RetireeParModeration ? signalements.Count : nbEnAttente;
        bool estAgence = !string.IsNullOrWhiteSpace(bien.AgenceNom);

        return new AnnonceSignaleeDetail(
            bien.Id,
            FormaterReference(bien.Id),
            bien.Titre,
            bien.Description,
            bien.Localite,
            bien.CodePostal,
            bien.TypeBien,
            bien.TypeTransaction,
            bien.Prix,
            bien.ImageUrl,
            estAgence ? bien.AgenceNom! : $"{bien.AnnonceurPrenom} {bien.AnnonceurNom}".Trim(),
            bien.AnnonceurEmail,
            estAgence ? TypeAnnonceurModeration.Agence : TypeAnnonceurModeration.Particulier,
            bien.StatutPublication == StatutAnnonce.RetireeParModeration
                ? StatutAnnonceModeration.Retiree
                : StatutAnnonceModeration.AExaminer,
            signalements.Count,
            ReglesModerationAdmin.EvaluerPriorite(nbPriorite),
            derniereDecision is not null
                ? new DecisionModeration(derniereDecision.MotifDecision!, ToUtcOffset(derniereDecision.DateTraitementUtc!.Value))
                : null,
            signalements.Select(s => new SignalementContenu(
                s.Id, s.Motif, s.Commentaire, ToUtcOffset(s.DateSignalement), s.Statut)).ToList());
    }

    public async Task<SortieRetraitAnnonce> RetirerAnnonceAsync(
        int bienId,
        int adminId,
        string motif,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default)
    {
        await using var tx = _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;

        var bien = await _db.Biens
            .Include(b => b.Annonceur).ThenInclude(a => a.IdentityUser)
            .FirstOrDefaultAsync(b => b.Id == bienId, cancellationToken);

        if (bien is null)
            return new SortieRetraitAnnonce(ResultatRetraitAnnonce.AnnonceIntrouvable, null, null, null, null);

        if (bien.StatutPublication == StatutAnnonce.RetireeParModeration)
        {
            var existante = await _db.SignalementsBiens.AsNoTracking()
                .Where(s => s.BienId == bienId && s.MotifDecision != null && s.DateTraitementUtc != null)
                .OrderByDescending(s => s.DateTraitementUtc)
                .Select(s => new DecisionModeration(s.MotifDecision!, ToUtcOffset(s.DateTraitementUtc!.Value)))
                .FirstOrDefaultAsync(cancellationToken);
            return new SortieRetraitAnnonce(ResultatRetraitAnnonce.DejaRetiree, existante, bien.Titre, null, null);
        }

        DateTime now = nowUtc.UtcDateTime;
        bien.StatutPublication = StatutAnnonce.RetireeParModeration;

        var signalements = await _db.SignalementsBiens
            .Where(s => s.BienId == bienId && s.Statut == ReglesModerationAdmin.StatutSignalementEnAttente)
            .ToListAsync(cancellationToken);

        foreach (var s in signalements)
        {
            s.Statut = ReglesModerationAdmin.StatutSignalementAnnonceRetiree;
            s.MotifDecision = motif;
            s.DateTraitementUtc = now;
            s.AdminId = adminId;
        }

        await _db.SaveChangesAsync(cancellationToken);
        if (tx is not null) await tx.CommitAsync(cancellationToken);

        return new SortieRetraitAnnonce(
            ResultatRetraitAnnonce.Retiree,
            new DecisionModeration(motif, nowUtc),
            bien.Titre,
            bien.Annonceur.IdentityUser.Email,
            bien.Annonceur.Prenom,
            bien.Annonceur.AgenceId);
    }

    internal static string FormaterReference(int bienId) => $"AN-{bienId:D4}";

    private static DateTimeOffset ToUtcOffset(DateTime dt) =>
        new(DateTime.SpecifyKind(dt, DateTimeKind.Utc));
}
