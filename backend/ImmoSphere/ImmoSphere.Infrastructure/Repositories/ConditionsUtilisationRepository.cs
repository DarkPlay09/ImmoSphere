using System.Data;
using ImmoSphere.Domain.Core.ConditionsUtilisation;
using ImmoSphere.Domain.Core.Faq;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>Versions des conditions d'utilisation : brouillon (non public) et versions publiées (UC 36).</summary>
public sealed class ConditionsUtilisationRepository : IConditionsUtilisationRepository
{
    private readonly ApplicationDbContext _db;

    public ConditionsUtilisationRepository(ApplicationDbContext db) => _db = db;

    public async Task<EtatConditionsUtilisation> GetEtatAsync(CancellationToken cancellationToken = default)
    {
        var publiee = await Versions().AsNoTracking()
            .Where(v => v.DatePublicationUtc != null)
            .OrderByDescending(v => v.DatePublicationUtc)
            .FirstOrDefaultAsync(cancellationToken);
        var brouillon = await Versions().AsNoTracking()
            .FirstOrDefaultAsync(v => v.DatePublicationUtc == null, cancellationToken);

        return new EtatConditionsUtilisation(
            publiee is null ? null : ToVersion(publiee),
            brouillon is null ? null : ToVersion(brouillon));
    }

    public async Task<ConditionsUtilisationPubliees?> GetPublieesAsync(
        string codeLangue,
        CancellationToken cancellationToken = default)
    {
        var lignes = await _db.VersionsConditionsUtilisation.AsNoTracking()
            .Where(v => v.DatePublicationUtc != null)
            .OrderByDescending(v => v.DatePublicationUtc)
            .Take(1)
            .SelectMany(v => v.Traductions
                .Where(t => t.CodeLangue == codeLangue || t.CodeLangue == LanguesFaq.Francais)
                .Select(t => new { t.CodeLangue, t.Contenu, v.DatePublicationUtc }))
            .ToListAsync(cancellationToken);

        var choisie = lignes.FirstOrDefault(l => l.CodeLangue == codeLangue)
            ?? lignes.FirstOrDefault(l => l.CodeLangue == LanguesFaq.Francais);

        return choisie is null
            ? null
            : new ConditionsUtilisationPubliees(choisie.CodeLangue, choisie.Contenu, ToUtcOffset(choisie.DatePublicationUtc!.Value));
    }

    public async Task<VersionConditionsUtilisation> EnregistrerBrouillonAsync(
        int adminId,
        IReadOnlyDictionary<string, string> contenus,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default)
    {
        await using var tx = await DebuterTransactionAsync(cancellationToken);
        DateTime now = nowUtc.UtcDateTime;

        var brouillon = await Versions().FirstOrDefaultAsync(v => v.DatePublicationUtc == null, cancellationToken);
        if (brouillon is null)
        {
            brouillon = new VersionConditionsUtilisationEntity { DateCreationUtc = now };
            _db.VersionsConditionsUtilisation.Add(brouillon);
        }

        brouillon.DateModificationUtc = now;
        brouillon.AuteurId = adminId;
        RemplacerTraductions(brouillon, contenus);

        await _db.SaveChangesAsync(cancellationToken);
        if (tx is not null) await tx.CommitAsync(cancellationToken);
        return ToVersion(brouillon);
    }

    public async Task<(ResultatPublicationConditions Resultat, VersionConditionsUtilisation? Version)> PublierBrouillonAsync(
        int adminId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default)
    {
        await using var tx = await DebuterTransactionAsync(cancellationToken);

        var brouillon = await Versions().FirstOrDefaultAsync(v => v.DatePublicationUtc == null, cancellationToken);
        if (brouillon is null)
        {
            return (ResultatPublicationConditions.AucunBrouillon, null);
        }

        if (!brouillon.Traductions.Any(t => t.CodeLangue == LanguesFaq.Francais && t.Contenu.Trim().Length > 0))
        {
            return (ResultatPublicationConditions.TexteFrancaisVide, null);
        }

        brouillon.DatePublicationUtc = nowUtc.UtcDateTime;
        brouillon.PublieParId = adminId;

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ModerationAvisHelper.EstConflitConcurrencePostgres(ex))
        {
            // Publication simultanée par un autre administrateur : le brouillon n'existe plus.
            return (ResultatPublicationConditions.AucunBrouillon, null);
        }

        return (ResultatPublicationConditions.Publiee, ToVersion(brouillon));
    }

    /// <summary>Met à jour les textes en place (clé composite version + langue), supprime les langues vidées.</summary>
    private void RemplacerTraductions(
        VersionConditionsUtilisationEntity version,
        IReadOnlyDictionary<string, string> contenus)
    {
        foreach (var traduction in version.Traductions.Where(t => !contenus.ContainsKey(t.CodeLangue)).ToList())
        {
            _db.TraductionsConditionsUtilisation.Remove(traduction);
            version.Traductions.Remove(traduction);
        }

        foreach (var (langue, contenu) in contenus)
        {
            var existante = version.Traductions.FirstOrDefault(t => t.CodeLangue == langue);
            if (existante is null)
            {
                version.Traductions.Add(new TraductionConditionsUtilisationEntity { CodeLangue = langue, Contenu = contenu });
            }
            else
            {
                existante.Contenu = contenu;
            }
        }
    }

    private IQueryable<VersionConditionsUtilisationEntity> Versions() =>
        _db.VersionsConditionsUtilisation.Include(v => v.Traductions);

    private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction?> DebuterTransactionAsync(
        CancellationToken cancellationToken) =>
        _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;

    private static VersionConditionsUtilisation ToVersion(VersionConditionsUtilisationEntity version) => new(
        version.Id,
        version.Traductions.ToDictionary(t => t.CodeLangue, t => t.Contenu),
        ToUtcOffset(version.DateModificationUtc),
        version.DatePublicationUtc is null ? null : ToUtcOffset(version.DatePublicationUtc.Value));

    private static DateTimeOffset ToUtcOffset(DateTime dt) =>
        new(DateTime.SpecifyKind(dt, DateTimeKind.Utc));
}
