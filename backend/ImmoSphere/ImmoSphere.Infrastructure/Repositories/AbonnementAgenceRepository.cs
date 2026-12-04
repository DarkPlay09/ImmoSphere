using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Abonnement d'une agence (UC26, US 26.7), lu sur le modèle existant : une souscription (<c>souscription</c>)
/// appartient à un utilisateur ; celle de l'agence est la souscription active d'un de ses membres.
/// </summary>
public sealed class AbonnementAgenceRepository : IAbonnementAgenceRepository
{
    private readonly ApplicationDbContext _db;

    public AbonnementAgenceRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    /// <summary>Même définition d'une souscription active que le quota de création d'annonces (<see cref="BienRepository"/>).</summary>
    public Task<SouscriptionAgence?> FindSouscriptionActiveAsync(int agenceId, DateOnly date, CancellationToken cancellationToken) =>
        _db.Souscriptions
            .AsNoTracking()
            .Where(s => s.Utilisateur != null && s.Utilisateur.AgenceId == agenceId
                && s.StatutSouscription != null
                && s.StatutSouscription.Libelle == RegleAbonnementAgence.StatutActif
                && (s.DateDebut == null || s.DateDebut <= date)
                && (s.DateFin == null || s.DateFin >= date)
                && s.Abonnement != null)
            .OrderByDescending(s => s.DateFin)
            .ThenByDescending(s => s.Id)
            .Select(s => new SouscriptionAgence(s.Abonnement!.Nom, s.Abonnement.Duree, s.DateDebut, s.DateFin))
            .FirstOrDefaultAsync(cancellationToken);

    /// <summary>Annonces publiées : même règle que le reste du site (statut « publiée »), annonceur membre de l'agence.</summary>
    public async Task<CapacitesAgence> GetCapacitesAsync(int agenceId, CancellationToken cancellationToken)
    {
        int annoncesPubliees = await _db.Biens
            .AsNoTracking()
            .CountAsync(b => b.StatutPublication == StatutAnnonce.Publiee && b.Annonceur.AgenceId == agenceId, cancellationToken);

        int agents = await AgentsAgenceQuery.Agents(_db, agenceId).AsNoTracking().CountAsync(cancellationToken);

        return new CapacitesAgence(annoncesPubliees, agents);
    }
}
