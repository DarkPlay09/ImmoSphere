using System.Data;
using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using static ImmoSphere.Infrastructure.Repositories.ModerationAvisHelper;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Accès aux données pour la modération des avis signalés (UC 34).
/// La suppression efface réellement l'avis de <c>avis</c> (recalcul automatique des notes moyennes)
/// et consigne une archive dans <c>decision_moderation_avis</c> (unicité atomique 409 + onglet Supprimés).
/// </summary>
public sealed class ModerationAvisRepository : IModerationAvisRepository
{
    private readonly ApplicationDbContext _db;

    public ModerationAvisRepository(ApplicationDbContext db) => _db = db;

    public async Task<PageAvisSignales> ListAsync(
        RechercheAvisSignales recherche,
        CancellationToken cancellationToken = default)
    {
        var avisEnAttenteQuery = _db.Avis.AsNoTracking()
            .Where(a => _db.SignalementsAvis.Any(s =>
                s.AvisId == a.Id && s.Statut == ReferentielSignalementAvis.StatutEnAttente));

        int nbAExaminer = await avisEnAttenteQuery.CountAsync(cancellationToken);
        int nbSupprimes = await _db.DecisionsModerationAvis.AsNoTracking().CountAsync(cancellationToken);
        var compteurs = new CompteursAvisSignales(nbAExaminer, nbSupprimes);

        return recherche.Statut == StatutAvisModeration.Supprime
            ? await ListSupprimesAsync(recherche, compteurs, cancellationToken)
            : await ListAExaminerAsync(avisEnAttenteQuery, recherche, compteurs, cancellationToken);
    }

    public async Task<AvisSignaleDetail?> GetDetailAsync(int avisId, CancellationToken cancellationToken = default)
    {
        var archive = await _db.DecisionsModerationAvis.AsNoTracking()
            .FirstOrDefaultAsync(d => d.AvisId == avisId, cancellationToken);
        if (archive is not null)
            return ToDetailArchive(archive);

        var avis = await _db.Avis.AsNoTracking()
            .Where(a => a.Id == avisId)
            .Select(a => new
            {
                a.Id, a.Libelle, Note = a.NbEtoiles ?? 0, a.DatePublication,
                EstAcheteurVerifie = a.VenteId != null,
                AuteurPrenom = a.Auteur != null ? a.Auteur.Prenom : string.Empty,
                AuteurNom = a.Auteur != null ? a.Auteur.Nom : string.Empty,
                AuteurEmail = a.Auteur != null ? a.Auteur.IdentityUser.Email : null,
                AuteurIdentityId = a.Auteur != null ? a.Auteur.IdentityUserId : null,
                EvaluePrenom = a.UtilisateurEvalue != null ? a.UtilisateurEvalue.Prenom : string.Empty,
                EvalueNom = a.UtilisateurEvalue != null ? a.UtilisateurEvalue.Nom : string.Empty,
                EvalueAgenceNom = a.UtilisateurEvalue != null && a.UtilisateurEvalue.Agence != null
                    ? a.UtilisateurEvalue.Agence.Nom : null,
                EvalueIdentityId = a.UtilisateurEvalue != null ? a.UtilisateurEvalue.IdentityUserId : null,
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (avis is null) return null;

        var signalements = await _db.SignalementsAvis.AsNoTracking()
            .Where(s => s.AvisId == avisId)
            .OrderByDescending(s => s.DateSignalement)
            .Select(s => new SignalementContenu(s.Id, s.Motif, s.Commentaire, ToUtcOffset(s.DateSignalement), s.Statut))
            .ToListAsync(cancellationToken);

        var (profilNom, profilType) = await ResoudreProfilEvalueAsync(
            avis.EvalueAgenceNom, avis.EvaluePrenom, avis.EvalueNom, avis.EvalueIdentityId, cancellationToken);
        string auteurRole = await ResoudreRoleAuteurAsync(avis.AuteurIdentityId, cancellationToken);
        int nbEnAttente = signalements.Count(s => s.Statut == ReferentielSignalementAvis.StatutEnAttente);

        return new AvisSignaleDetail(
            avis.Id, FormaterReference(avis.Id),
            avis.AuteurPrenom, avis.AuteurNom, avis.AuteurEmail, auteurRole, avis.EstAcheteurVerifie,
            profilNom, profilType, avis.Note, avis.Libelle, ToUtcOffset(avis.DatePublication),
            StatutAvisModeration.AExaminer, nbEnAttente,
            ReglesModerationAdmin.EvaluerPriorite(nbEnAttente), null, signalements);
    }

    public async Task<SortieSuppressionAvis> SupprimerAvisAsync(
        int avisId,
        int adminId,
        string motif,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default)
    {
        await using var tx = _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;

        var dejaSupprime = await _db.DecisionsModerationAvis.AsNoTracking()
            .FirstOrDefaultAsync(d => d.AvisId == avisId, cancellationToken);
        if (dejaSupprime is not null)
        {
            return new SortieSuppressionAvis(
                ResultatSuppressionAvisStatut.DejaSupprime,
                new DecisionModeration(dejaSupprime.MotifDecision, ToUtcOffset(dejaSupprime.DateTraitementUtc)),
                null, null, dejaSupprime.ProfilEvalueNom, null, 0);
        }

        var avis = await _db.Avis
            .Include(a => a.Auteur).ThenInclude(u => u!.IdentityUser)
            .Include(a => a.UtilisateurEvalue).ThenInclude(u => u!.Agence)
            .FirstOrDefaultAsync(a => a.Id == avisId, cancellationToken);

        if (avis is null)
            return new SortieSuppressionAvis(ResultatSuppressionAvisStatut.AvisIntrouvable, null, null, null, null, null, 0);

        var signalements = await _db.SignalementsAvis.AsNoTracking()
            .Where(s => s.AvisId == avisId)
            .OrderByDescending(s => s.DateSignalement)
            .ToListAsync(cancellationToken);

        var (profilNom, profilType) = await ResoudreProfilEvalueAsync(
            avis.UtilisateurEvalue?.Agence?.Nom,
            avis.UtilisateurEvalue?.Prenom ?? string.Empty,
            avis.UtilisateurEvalue?.Nom ?? string.Empty,
            avis.UtilisateurEvalue?.IdentityUserId,
            cancellationToken);
        string auteurRole = await ResoudreRoleAuteurAsync(avis.Auteur?.IdentityUserId, cancellationToken);

        int? agenceIdEvaluee = avis.UtilisateurEvalue?.AgenceId;
        int? utilisateurEvalueId = avis.UtilisateurEvalueId;

        _db.DecisionsModerationAvis.Add(
            CreerArchive(avis, auteurRole, profilNom, profilType, signalements, adminId, motif, nowUtc));
        _db.Avis.Remove(avis);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (EstConflitConcurrencePostgres(ex))
        {
            var existante = await _db.DecisionsModerationAvis.AsNoTracking()
                .Where(d => d.AvisId == avisId)
                .Select(d => new DecisionModeration(d.MotifDecision, ToUtcOffset(d.DateTraitementUtc)))
                .FirstOrDefaultAsync(cancellationToken);
            return new SortieSuppressionAvis(ResultatSuppressionAvisStatut.DejaSupprime, existante, null, null, profilNom, null, 0);
        }

        var (nouvelleMoyenne, nouveauNombre) = await RecalculerMoyenneProfilAsync(agenceIdEvaluee, utilisateurEvalueId, cancellationToken);

        return new SortieSuppressionAvis(
            ResultatSuppressionAvisStatut.Supprime,
            new DecisionModeration(motif, nowUtc),
            avis.Auteur?.IdentityUser.Email,
            avis.Auteur?.Prenom,
            profilNom,
            nouvelleMoyenne,
            nouveauNombre);
    }

    private async Task<PageAvisSignales> ListAExaminerAsync(
        IQueryable<AvisEntity> source,
        RechercheAvisSignales recherche,
        CompteursAvisSignales compteurs,
        CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(recherche.Texte))
        {
            string motif = recherche.Texte.ToLower();
            source = source.Where(a =>
                (a.Libelle != null && a.Libelle.ToLower().Contains(motif))
                || (a.Auteur != null && (a.Auteur.Prenom + " " + a.Auteur.Nom).ToLower().Contains(motif))
                || (a.UtilisateurEvalue != null && (a.UtilisateurEvalue.Prenom + " " + a.UtilisateurEvalue.Nom).ToLower().Contains(motif))
                || (a.UtilisateurEvalue != null && a.UtilisateurEvalue.Agence != null && a.UtilisateurEvalue.Agence.Nom.ToLower().Contains(motif))
                || ("av-" + a.Id).Contains(motif));
        }

        int total = await source.CountAsync(ct);
        int totalPages = total == 0 ? 1 : (int)Math.Ceiling(total / (double)recherche.TaillePage);
        int skip = (recherche.Page - 1) * recherche.TaillePage;

        var notaires = ComptesAvecRole(RoleNames.Notaire);
        var agents = ComptesAvecRole(RoleNames.AgentImmobilier);
        var gestionnaires = ComptesAvecRole(RoleNames.AgentGestionnaire);

        var lignes = await source
            .Select(a => new
            {
                a.Id,
                AuteurPrenom = a.Auteur != null ? a.Auteur.Prenom : string.Empty,
                AuteurNom = a.Auteur != null ? a.Auteur.Nom : string.Empty,
                EstAcheteurVerifie = a.VenteId != null,
                EvalueAgenceNom = a.UtilisateurEvalue != null && a.UtilisateurEvalue.Agence != null ? a.UtilisateurEvalue.Agence.Nom : null,
                EvaluePrenom = a.UtilisateurEvalue != null ? a.UtilisateurEvalue.Prenom : string.Empty,
                EvalueNom = a.UtilisateurEvalue != null ? a.UtilisateurEvalue.Nom : string.Empty,
                EvalueEstNotaire = a.UtilisateurEvalue != null && notaires.Contains(a.UtilisateurEvalue.IdentityUserId),
                EvalueEstAgent = a.UtilisateurEvalue != null && (agents.Contains(a.UtilisateurEvalue.IdentityUserId) || gestionnaires.Contains(a.UtilisateurEvalue.IdentityUserId)),
                Note = a.NbEtoiles ?? 0,
                a.Libelle,
                a.DatePublication,
                NbSignalements = _db.SignalementsAvis.Count(s => s.AvisId == a.Id && s.Statut == ReferentielSignalementAvis.StatutEnAttente),
                Dernier = _db.SignalementsAvis
                    .Where(s => s.AvisId == a.Id && s.Statut == ReferentielSignalementAvis.StatutEnAttente)
                    .OrderByDescending(s => s.DateSignalement)
                    .Select(s => new { s.Motif, s.DateSignalement })
                    .FirstOrDefault(),
            })
            .OrderByDescending(x => x.Dernier != null ? x.Dernier.DateSignalement : DateTime.MinValue)
            .ThenByDescending(x => x.Id)
            .Skip(skip)
            .Take(recherche.TaillePage)
            .ToListAsync(ct);

        var elements = lignes.Select(x =>
        {
            var (profilNom, profilType) = ClasserProfil(x.EvalueAgenceNom, x.EvaluePrenom, x.EvalueNom, x.EvalueEstNotaire, x.EvalueEstAgent);
            return new AvisSignaleResume(
                x.Id, FormaterReference(x.Id),
                x.AuteurPrenom, x.AuteurNom, RoleNames.Client, x.EstAcheteurVerifie,
                profilNom, profilType, x.Note, x.Libelle, ToUtcOffset(x.DatePublication),
                x.Dernier?.Motif ?? ReferentielSignalementAvis.MotifAutre,
                x.NbSignalements, ReglesModerationAdmin.EvaluerPriorite(x.NbSignalements),
                ToUtcOffset(x.Dernier?.DateSignalement ?? x.DatePublication),
                StatutAvisModeration.AExaminer, null);
        }).ToList();

        return new PageAvisSignales(elements, total, recherche.Page, recherche.TaillePage, totalPages, compteurs);
    }

    private async Task<PageAvisSignales> ListSupprimesAsync(
        RechercheAvisSignales recherche,
        CompteursAvisSignales compteurs,
        CancellationToken ct)
    {
        var query = _db.DecisionsModerationAvis.AsNoTracking();
        if (!string.IsNullOrEmpty(recherche.Texte))
        {
            string motif = recherche.Texte.ToLower();
            query = query.Where(d =>
                (d.Commentaire != null && d.Commentaire.ToLower().Contains(motif))
                || (d.AuteurPrenom + " " + d.AuteurNom).ToLower().Contains(motif)
                || d.ProfilEvalueNom.ToLower().Contains(motif)
                || ("av-" + d.AvisId).Contains(motif));
        }

        int total = await query.CountAsync(ct);
        int totalPages = total == 0 ? 1 : (int)Math.Ceiling(total / (double)recherche.TaillePage);
        int skip = (recherche.Page - 1) * recherche.TaillePage;

        var lignes = await query
            .OrderByDescending(d => d.DateTraitementUtc)
            .Skip(skip)
            .Take(recherche.TaillePage)
            .ToListAsync(ct);

        return new PageAvisSignales(
            lignes.Select(ToResumeArchive).ToList(),
            total, recherche.Page, recherche.TaillePage, totalPages, compteurs);
    }

    private async Task<(double? Moyenne, int Nombre)> RecalculerMoyenneProfilAsync(
        int? agenceId, int? utilisateurEvalueId, CancellationToken ct)
    {
        IQueryable<AvisEntity> avisNotes = _db.Avis.AsNoTracking().Where(a => a.NbEtoiles != null);
        if (agenceId.HasValue)
            avisNotes = avisNotes.Where(a => a.UtilisateurEvalue != null && a.UtilisateurEvalue.AgenceId == agenceId.Value);
        else if (utilisateurEvalueId.HasValue)
            avisNotes = avisNotes.Where(a => a.UtilisateurEvalueId == utilisateurEvalueId.Value);
        else
            return (null, 0);

        int count = await avisNotes.CountAsync(ct);
        double? avg = count == 0 ? null : await avisNotes.AverageAsync(a => (double?)a.NbEtoiles, ct);
        return (avg.HasValue ? Math.Round(avg.Value, 2) : null, count);
    }

    private async Task<(string Nom, TypeProfilEvalueModeration Type)> ResoudreProfilEvalueAsync(
        string? agenceNom, string prenom, string nom, string? identityUserId, CancellationToken ct)
    {
        bool estNotaire = false, estAgent = false;
        if (!string.IsNullOrWhiteSpace(identityUserId))
        {
            var roles = await (from ur in _db.UserRoles
                               join r in _db.Roles on ur.RoleId equals r.Id
                               where ur.UserId == identityUserId && r.Name != null
                               select r.Name!).ToListAsync(ct);
            estNotaire = roles.Contains(RoleNames.Notaire);
            estAgent = roles.Contains(RoleNames.AgentImmobilier) || roles.Contains(RoleNames.AgentGestionnaire);
        }

        return ClasserProfil(agenceNom, prenom, nom, estNotaire, estAgent);
    }

    private async Task<string> ResoudreRoleAuteurAsync(string? identityUserId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(identityUserId)) return RoleNames.Client;
        return await (from ur in _db.UserRoles
                      join r in _db.Roles on ur.RoleId equals r.Id
                      where ur.UserId == identityUserId && r.Name != null
                      select r.Name!).FirstOrDefaultAsync(ct) ?? RoleNames.Client;
    }

    private IQueryable<string> ComptesAvecRole(string role) =>
        _db.UserRoles.Where(ur => _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == role)).Select(ur => ur.UserId);
}
