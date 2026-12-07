using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Rattachement d'un professionnel à une agence et retrait d'un agent (UC27).
/// Les modifications sont des mises à jour conditionnelles exécutées par la base : deux gestionnaires
/// qui ajoutent le même agent en même temps ne peuvent pas réussir tous les deux.
/// </summary>
public sealed class RattachementAgentRepository : IRattachementAgentRepository
{
    private static readonly StatutAnnonce[] StatutsAnnoncesEnCours = [StatutAnnonce.Brouillon, StatutAnnonce.Publiee];

    private readonly ApplicationDbContext _db;

    public RattachementAgentRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<ProfessionnelTrouve?> FindProfessionnelAsync(string email, CancellationToken cancellationToken)
    {
        // Même normalisation qu'Identity (NormalizedEmail en majuscules) : comparaison exacte, sans casse, indexée.
        string emailNormalise = email.ToUpperInvariant();
        var agentsImmobiliers = ComptesAvecRole(RoleNames.AgentImmobilier);
        var gestionnaires = ComptesAvecRole(RoleNames.AgentGestionnaire);

        return _db.Utilisateurs
            .AsNoTracking()
            .Where(u => u.IdentityUser.NormalizedEmail == emailNormalise && agentsImmobiliers.Contains(u.IdentityUserId))
            .Select(u => new ProfessionnelTrouve(
                u.Id,
                u.Prenom,
                u.Nom,
                u.IdentityUser.Email!,
                gestionnaires.Contains(u.IdentityUserId)
                    ? RoleMembreEquipe.AgentGestionnaire
                    : RoleMembreEquipe.AgentImmobilier,
                u.AgenceId))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> RattacherAsync(int agentId, int agenceId, CancellationToken cancellationToken)
    {
        int modifies = await _db.Utilisateurs
            .Where(u => u.Id == agentId && u.AgenceId == null)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.AgenceId, agenceId), cancellationToken);
        return modifies == 1;
    }

    public Task<AgentARetirer?> FindAgentAsync(int agenceId, int agentId, CancellationToken cancellationToken)
    {
        var gestionnaires = ComptesAvecRole(RoleNames.AgentGestionnaire);

        return AgentsAgenceQuery.Agents(_db, agenceId)
            .AsNoTracking()
            .Where(u => u.Id == agentId)
            .Select(u => new AgentARetirer(
                u.Id,
                u.Prenom,
                u.IdentityUser.Email,
                gestionnaires.Contains(u.IdentityUserId),
                u.IdentityUserId))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<int> CountGestionnairesAsync(int agenceId, CancellationToken cancellationToken)
    {
        var gestionnaires = ComptesAvecRole(RoleNames.AgentGestionnaire);
        return AgentsAgenceQuery.Agents(_db, agenceId).CountAsync(u => gestionnaires.Contains(u.IdentityUserId), cancellationToken);
    }

    public Task<bool> HasAnnoncesEnCoursAsync(int agentId, CancellationToken cancellationToken) =>
        _db.Biens.AnyAsync(
            b => b.AnnonceurId == agentId && StatutsAnnoncesEnCours.Contains(b.StatutPublication),
            cancellationToken);

    public async Task<bool> DetacherAsync(int agentId, int agenceId, CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        int modifies = await _db.Utilisateurs
            .Where(u => u.Id == agentId && u.AgenceId == agenceId)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.AgenceId, (int?)null), cancellationToken);
        if (modifies != 1)
        {
            return false;
        }

        // Le rôle de gestionnaire vaut pour une agence : il ne doit pas suivre l'agent dans une autre.
        var compteAgent = _db.Utilisateurs.Where(u => u.Id == agentId).Select(u => u.IdentityUserId);
        await _db.UserRoles
            .Where(ur => compteAgent.Contains(ur.UserId) && RoleGestionnaire().Contains(ur.RoleId))
            .ExecuteDeleteAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> PromouvoirGestionnaireAsync(int agentId, int agenceId, CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        // Mise à jour neutre et conditionnelle : elle verrouille la ligne de l'agent jusqu'à la fin de la transaction,
        // si bien qu'un retrait simultané attend (ou a déjà vidé l'agence, et rien n'est modifié).
        int verrouilles = await AgentsAgenceQuery.Agents(_db, agenceId)
            .Where(u => u.Id == agentId)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.AgenceId, agenceId), cancellationToken);
        if (verrouilles != 1)
        {
            return false;
        }

        string compteAgent = await _db.Utilisateurs
            .Where(u => u.Id == agentId)
            .Select(u => u.IdentityUserId)
            .SingleAsync(cancellationToken);
        string roleGestionnaire = await RoleGestionnaire().SingleAsync(cancellationToken);
        _db.UserRoles.Add(new IdentityUserRole<string> { UserId = compteAgent, RoleId = roleGestionnaire });

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Déjà gestionnaire : une promotion concurrente a été enregistrée avant celle-ci (clé primaire du rôle).
            return false;
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private IQueryable<string> RoleGestionnaire() =>
        _db.Roles.Where(r => r.Name == RoleNames.AgentGestionnaire).Select(r => r.Id);

    /// <summary>Comptes Identity qui ont ce rôle (sous-requête, évaluée par la base).</summary>
    private IQueryable<string> ComptesAvecRole(string role) =>
        _db.UserRoles
            .Where(ur => _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == role))
            .Select(ur => ur.UserId);
}
