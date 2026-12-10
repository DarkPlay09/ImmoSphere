using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Compteurs de modération et signalements récents (tableau de bord admin). Les critères « à examiner »
/// sont ceux des pages de modération du lot D : au moins un signalement en attente, annonce non retirée.
/// </summary>
public sealed class TableauDeBordAdminRepository : ITableauDeBordAdminRepository
{
    private readonly ApplicationDbContext _db;

    public TableauDeBordAdminRepository(ApplicationDbContext db) => _db = db;

    public async Task<CompteursAdmin> GetCompteursModerationAsync(CancellationToken cancellationToken = default) => new(
        0,
        await UtilisateursSignales().CountAsync(cancellationToken),
        await AnnoncesSignalees().CountAsync(cancellationToken),
        await AvisSignales().CountAsync(cancellationToken));

    public async Task<IReadOnlyList<SignalementRecent>> ListSignalementsRecentsAsync(
        int nombre,
        CancellationToken cancellationToken = default)
    {
        var annonces = await AnnoncesSignalees()
            .Select(b => new LigneSignalement
            {
                Type = TypeSignalementRecent.Annonce,
                CibleId = b.Id,
                Titre = b.Titre ?? string.Empty,
                Dernier = SignalementsBiensEnAttente().Where(s => s.BienId == b.Id)
                    .OrderByDescending(s => s.DateSignalement)
                    .Select(s => new DernierSignalement { Motif = s.Motif, Commentaire = s.Commentaire, Date = s.DateSignalement })
                    .First(),
                Nombre = SignalementsBiensEnAttente().Count(s => s.BienId == b.Id),
                DateDernier = SignalementsBiensEnAttente().Where(s => s.BienId == b.Id).Max(s => s.DateSignalement),
            })
            .OrderByDescending(l => l.DateDernier).Take(nombre).ToListAsync(cancellationToken);

        var avis = await AvisSignales()
            .Select(a => new LigneSignalement
            {
                Type = TypeSignalementRecent.Avis,
                CibleId = a.Id,
                Titre = a.UtilisateurEvalue == null ? string.Empty
                    : a.UtilisateurEvalue.Agence != null ? a.UtilisateurEvalue.Agence.Nom
                    : a.UtilisateurEvalue.Prenom + " " + a.UtilisateurEvalue.Nom,
                Dernier = SignalementsAvisEnAttente().Where(s => s.AvisId == a.Id)
                    .OrderByDescending(s => s.DateSignalement)
                    .Select(s => new DernierSignalement { Motif = s.Motif, Commentaire = s.Commentaire, Date = s.DateSignalement })
                    .First(),
                Nombre = SignalementsAvisEnAttente().Count(s => s.AvisId == a.Id),
                DateDernier = SignalementsAvisEnAttente().Where(s => s.AvisId == a.Id).Max(s => s.DateSignalement),
            })
            .OrderByDescending(l => l.DateDernier).Take(nombre).ToListAsync(cancellationToken);

        var utilisateurs = await UtilisateursSignales()
            .Select(u => new LigneSignalement
            {
                Type = TypeSignalementRecent.Utilisateur,
                CibleId = u.Id,
                Titre = u.Prenom + " " + u.Nom,
                Dernier = SignalementsUtilisateursEnAttente().Where(s => s.UtilisateurSignaleId == u.Id)
                    .OrderByDescending(s => s.DateSignalement)
                    .Select(s => new DernierSignalement { Motif = s.Motif, Commentaire = s.Commentaire, Date = s.DateSignalement })
                    .First(),
                Nombre = SignalementsUtilisateursEnAttente().Count(s => s.UtilisateurSignaleId == u.Id),
                DateDernier = SignalementsUtilisateursEnAttente().Where(s => s.UtilisateurSignaleId == u.Id).Max(s => s.DateSignalement),
            })
            .OrderByDescending(l => l.DateDernier).Take(nombre).ToListAsync(cancellationToken);

        return annonces.Concat(avis).Concat(utilisateurs)
            .OrderByDescending(l => l.DateDernier)
            .Take(nombre)
            .Select(ToSignalement)
            .ToList();
    }

    private IQueryable<BienEntity> AnnoncesSignalees() =>
        _db.Biens.AsNoTracking().Where(b => b.StatutPublication != StatutAnnonce.RetireeParModeration
            && SignalementsBiensEnAttente().Any(s => s.BienId == b.Id));

    private IQueryable<AvisEntity> AvisSignales() =>
        _db.Avis.AsNoTracking().Where(a => SignalementsAvisEnAttente().Any(s => s.AvisId == a.Id));

    private IQueryable<UtilisateurEntity> UtilisateursSignales() =>
        _db.Utilisateurs.AsNoTracking().Where(u => SignalementsUtilisateursEnAttente().Any(s => s.UtilisateurSignaleId == u.Id));

    private IQueryable<SignalementBienEntity> SignalementsBiensEnAttente() =>
        _db.SignalementsBiens.Where(s => s.Statut == ReglesModerationAdmin.StatutSignalementEnAttente);

    private IQueryable<SignalementAvisEntity> SignalementsAvisEnAttente() =>
        _db.SignalementsAvis.Where(s => s.Statut == ReferentielSignalementAvis.StatutEnAttente);

    private IQueryable<SignalementUtilisateurEntity> SignalementsUtilisateursEnAttente() =>
        _db.SignalementsUtilisateurs.Where(s => s.Statut == ReglesModerationAdmin.StatutSignalementEnAttente);

    private static SignalementRecent ToSignalement(LigneSignalement ligne) => new(
        ligne.Type,
        ligne.CibleId,
        ligne.Titre.Trim(),
        ligne.Dernier.Motif,
        ligne.Dernier.Commentaire,
        new DateTimeOffset(DateTime.SpecifyKind(ligne.Dernier.Date, DateTimeKind.Utc)),
        ligne.Nombre,
        ReglesModerationAdmin.EvaluerPriorite(ligne.Nombre));

    private sealed class LigneSignalement
    {
        public TypeSignalementRecent Type { get; init; }
        public int CibleId { get; init; }
        public string Titre { get; init; } = string.Empty;
        public DernierSignalement Dernier { get; init; } = null!;
        public int Nombre { get; init; }
        public DateTime DateDernier { get; init; }
    }

    private sealed class DernierSignalement
    {
        public string Motif { get; init; } = string.Empty;
        public string? Commentaire { get; init; }
        public DateTime Date { get; init; }
    }
}
