
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

public sealed class HistoriqueConsultationBienRepository
    : IHistoriqueConsultationBienRepository
{
    private readonly ApplicationDbContext _context;

    public HistoriqueConsultationBienRepository(
        ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<int?> FindUtilisateurIdAsync(
        string identityUserId,
        CancellationToken cancellationToken = default)
    {
        return _context.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUserId == identityUserId)
            .Select(u => (int?)u.Id)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ConsultationBien>> GetRecentAsync(
        int utilisateurId,
        int maxCount,
        CancellationToken cancellationToken = default)
    {
        return await (
            from consultation in _context
                .HistoriquesConsultationsBiens.AsNoTracking()
            join bien in _context.Biens.AsNoTracking()
                on consultation.BienId equals bien.Id
            where consultation.UtilisateurId == utilisateurId
                && bien.StatutPublication == StatutAnnonce.Publiee
            orderby consultation.ConsulteLeUtc descending,
                consultation.BienId
            select new ConsultationBien(
                consultation.BienId,
                consultation.ConsulteLeUtc)
        )
        .Take(maxCount)
        .ToListAsync(cancellationToken);
    }

    public async Task<bool> RecordAsync(
        int utilisateurId,
        int bienId,
        int maxCount,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                cancellationToken);

        await LockUtilisateurAsync(
            utilisateurId,
            cancellationToken);

        var publishedStatus = StatutAnnonce.Publiee.ToString();

        var biens = await _context.Database.SqlQuery<int>(
            $"""
             SELECT id_bien AS "Value"
             FROM bien
             WHERE id_bien = {bienId}
               AND statut_publication = {publishedStatus}
             FOR SHARE
             """)
            .ToListAsync(cancellationToken);

        if (biens.Count == 0)
        {
            await transaction.RollbackAsync(cancellationToken);

            return false;
        }

        await _context.Database.ExecuteSqlInterpolatedAsync(
            $"""
             INSERT INTO historique_consultation_bien (
                 id_utilisateur,
                 id_bien,
                 consulte_le_utc
             )
             VALUES (
                 {utilisateurId},
                 {bienId},
                 statement_timestamp()
             )
             ON CONFLICT (id_utilisateur, id_bien)
             DO UPDATE SET
                 consulte_le_utc = EXCLUDED.consulte_le_utc
             """,
            cancellationToken);

        await _context.Database.ExecuteSqlInterpolatedAsync(
            $"""
             DELETE FROM historique_consultation_bien
             WHERE id_utilisateur = {utilisateurId}
               AND id_bien IN (
                   SELECT id_bien
                   FROM historique_consultation_bien
                   WHERE id_utilisateur = {utilisateurId}
                   ORDER BY consulte_le_utc DESC, id_bien ASC
                   OFFSET {maxCount}
               )
             """,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    public async Task ClearAsync(
        int utilisateurId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                cancellationToken);

        await LockUtilisateurAsync(
            utilisateurId,
            cancellationToken);

        await _context.HistoriquesConsultationsBiens
            .Where(h => h.UtilisateurId == utilisateurId)
            .ExecuteDeleteAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    private async Task LockUtilisateurAsync(
        int utilisateurId,
        CancellationToken cancellationToken)
    {
        var utilisateurs = await _context.Database.SqlQuery<int>(
            $"""
             SELECT id_utilisateur AS "Value"
             FROM utilisateur
             WHERE id_utilisateur = {utilisateurId}
             FOR UPDATE
             """)
            .ToListAsync(cancellationToken);

        if (utilisateurs.Count == 0)
        {
            throw new UnauthorizedAccessException(
                "Aucun profil utilisateur associé à ce compte.");
        }
    }
}
