using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Équipe d'une agence (UC26, US 26.2) : les agents de l'agence (<see cref="AgentsAgenceQuery"/>).
/// Tout est filtré, compté et trié par la base, en une requête.
/// </summary>
public sealed class EquipeAgenceRepository : IEquipeAgenceRepository
{
    /// <summary>Biens attribués : ceux que l'agent a en portefeuille (brouillons et annonces publiées), pas les retirés.</summary>
    private static readonly StatutAnnonce[] StatutsBiensAttribues = [StatutAnnonce.Brouillon, StatutAnnonce.Publiee];

    private readonly ApplicationDbContext _db;

    public EquipeAgenceRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<MembreEquipeAgence>> ListMembresAsync(
        int agenceId,
        RechercheEquipeAgence recherche,
        int limite,
        CancellationToken cancellationToken)
    {
        var membres = Projeter(Filtrer(AgentsDeLAgence(agenceId), recherche));
        return await membres.AsNoTracking().Take(limite).ToListAsync(cancellationToken);
    }

    public Task<MembreEquipeAgence?> FindMembreAsync(int agenceId, int agentId, CancellationToken cancellationToken) =>
        Projeter(AgentsDeLAgence(agenceId).Where(a => a.Utilisateur.Id == agentId))
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

    /// <summary>
    /// Agents tels qu'ils apparaissent dans l'équipe (gestionnaires d'abord, puis par nom),
    /// avec le nombre de biens dont chacun est l'annonceur.
    /// </summary>
    private IQueryable<MembreEquipeAgence> Projeter(IQueryable<AgentEquipe> agents)
    {
        var biensParAnnonceur = _db.Biens
            .Where(b => StatutsBiensAttribues.Contains(b.StatutPublication))
            .GroupBy(b => b.AnnonceurId)
            .Select(g => new { AnnonceurId = g.Key, Nombre = g.Count() });

        return
            from agent in agents
            join biens in biensParAnnonceur on agent.Utilisateur.Id equals biens.AnnonceurId into decomptes
            from biens in decomptes.DefaultIfEmpty()
            orderby agent.EstGestionnaire descending, agent.Utilisateur.Nom, agent.Utilisateur.Prenom
            select new MembreEquipeAgence(
                agent.Utilisateur.Id,
                agent.Utilisateur.Prenom,
                agent.Utilisateur.Nom,
                agent.Utilisateur.PhotoProfil,
                agent.EstGestionnaire ? RoleMembreEquipe.AgentGestionnaire : RoleMembreEquipe.AgentImmobilier,
                // Le modèle n'a pas de contact professionnel distinct : e-mail du compte et téléphone du profil.
                new ContactMembreEquipe(agent.Utilisateur.IdentityUser.Email, agent.Utilisateur.Telephone),
                (int?)biens!.Nombre ?? 0,
                agent.Utilisateur.IdentityUser.EmailConfirmed ? StatutMembreEquipe.Actif : StatutMembreEquipe.EnAttente);
    }

    private IQueryable<AgentEquipe> AgentsDeLAgence(int agenceId) =>
        AgentsAgenceQuery.Agents(_db, agenceId)
            .Select(u => new AgentEquipe
            {
                Utilisateur = u,
                EstGestionnaire = _db.UserRoles.Any(ur => ur.UserId == u.IdentityUserId
                    && _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == RoleNames.AgentGestionnaire)),
            });

    private static IQueryable<AgentEquipe> Filtrer(IQueryable<AgentEquipe> agents, RechercheEquipeAgence recherche)
    {
        if (recherche.Texte is { } texte)
        {
            // Comparaison en minuscules, traduite en SQL (lower(...) LIKE ...) : aucune évaluation côté client.
            string motif = texte.ToLower();
            agents = agents.Where(a =>
                (a.Utilisateur.Prenom + " " + a.Utilisateur.Nom).ToLower().Contains(motif)
                || (a.Utilisateur.Nom + " " + a.Utilisateur.Prenom).ToLower().Contains(motif)
                || (a.Utilisateur.IdentityUser.Email != null
                    && a.Utilisateur.IdentityUser.Email.ToLower().Contains(motif)));
        }

        return recherche.Role switch
        {
            RoleMembreEquipe.AgentGestionnaire => agents.Where(a => a.EstGestionnaire),
            RoleMembreEquipe.AgentImmobilier => agents.Where(a => !a.EstGestionnaire),
            _ => agents,
        };
    }

    /// <summary>Utilisateur de l'agence et ses rôles, calculés par la base.</summary>
    private sealed class AgentEquipe
    {
        public UtilisateurEntity Utilisateur { get; init; } = null!;
        public bool EstGestionnaire { get; init; }
    }
}
