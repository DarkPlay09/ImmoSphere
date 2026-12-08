using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Mappers;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>Persistance EF Core des signalements d'avis (US 9.3 et US 23.2).</summary>
public sealed class SignalementAvisRepository : ISignalementAvisRepository
{
    private readonly ApplicationDbContext _context;

    public SignalementAvisRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<int?> FindUtilisateurIdAsync(string identityUserId, CancellationToken cancellationToken = default) =>
        _context.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUserId == identityUserId)
            .Select(u => (int?)u.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<CibleSignalementAvis?> FindAvisPublicAsync(int avisId, CancellationToken cancellationToken = default) =>
        _context.Avis
            .AsNoTracking()
            .Where(a => a.Id == avisId && a.NbEtoiles != null)
            .Select(a => new CibleSignalementAvis(
                a.Id,
                a.AuteurId,
                a.UtilisateurEvalue != null ? a.UtilisateurEvalue.AgenceId : null))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<bool> ExisteAsync(int avisId, int auteurSignalementId, CancellationToken cancellationToken = default) =>
        _context.SignalementsAvis
            .AsNoTracking()
            .AnyAsync(s => s.AvisId == avisId && s.AuteurId == auteurSignalementId, cancellationToken);

    public async Task<SignalementAvis> CreerAsync(
        int avisId,
        int auteurSignalementId,
        string motif,
        string? commentaire,
        DateTime dateSignalementUtc,
        CancellationToken cancellationToken = default)
    {
        var entity = new SignalementAvisEntity
        {
            AvisId = avisId,
            AuteurId = auteurSignalementId,
            Motif = motif,
            Commentaire = commentaire,
            DateSignalement = dateSignalementUtc,
            Statut = ReferentielSignalementAvis.StatutEnAttente,
        };

        _context.SignalementsAvis.Add(entity);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Deux signalements simultanés du même auteur sur le même avis : l'index unique refuse le second.
            throw new AvisDejaSignaleException(avisId);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            // L'avis a été supprimé entre la lecture et l'enregistrement.
            throw new AvisSignalementIntrouvableException(avisId);
        }

        return new SignalementAvis(
            entity.Id,
            entity.AvisId,
            entity.Motif,
            entity.Commentaire,
            AvisMapper.EnUtc(entity.DateSignalement),
            entity.Statut);
    }

    public async Task<IReadOnlySet<int>> GetAvisSignalesParUtilisateurAsync(
        int auteurSignalementId,
        IReadOnlyCollection<int> avisIds,
        CancellationToken cancellationToken = default)
    {
        if (avisIds.Count == 0)
        {
            return new HashSet<int>();
        }

        var ids = await _context.SignalementsAvis
            .AsNoTracking()
            .Where(s => s.AuteurId == auteurSignalementId && avisIds.Contains(s.AvisId))
            .Select(s => s.AvisId)
            .ToListAsync(cancellationToken);

        return ids.ToHashSet();
    }
}
