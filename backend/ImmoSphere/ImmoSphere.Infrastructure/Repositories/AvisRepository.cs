using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Mappers;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Avis d'une agence : ceux reçus par ses agents (<c>avis.id_utilisateur_evalue</c> → <c>utilisateur.id_agence</c>),
/// notés uniquement, comme la note de la liste des agences (<see cref="AgenceRepository"/>).
/// </summary>
public class AvisRepository : IAvisRepository
{
    private readonly ApplicationDbContext _context;

    public AvisRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<StatistiquesAvis> GetStatistiquesByAgenceAsync(
        int agenceId,
        CancellationToken cancellationToken = default)
    {
        double? moyenne = await AvisNotesDeLAgence(agenceId)
            .AverageAsync(avis => (double?)avis.NbEtoiles, cancellationToken);

        // Un seul GROUP BY : nombre d'avis par note présente (au plus 5 lignes).
        var repartition = await AvisNotesDeLAgence(agenceId)
            .GroupBy(avis => avis.NbEtoiles!.Value)
            .Select(groupe => new RepartitionNote(groupe.Key, groupe.Count()))
            .ToListAsync(cancellationToken);

        return new StatistiquesAvis(moyenne, repartition);
    }

    public async Task<IReadOnlyList<AvisAgence>> GetPageByAgenceAsync(
        int agenceId,
        int offset,
        int count,
        CancellationToken cancellationToken = default)
    {
        var lignes = await AvisNotesDeLAgence(agenceId)
            .OrderByDescending(avis => avis.DatePublication)
            .ThenByDescending(avis => avis.Id)
            .Skip(offset)
            .Take(count)
            .Select(avis => new AvisLigne
            {
                Id = avis.Id,
                Note = avis.NbEtoiles!.Value,
                Libelle = avis.Libelle,
                DatePublication = avis.DatePublication,
                PrenomAuteur = avis.Auteur != null ? avis.Auteur.Prenom : null,
                NomAuteur = avis.Auteur != null ? avis.Auteur.Nom : null,
            })
            .ToListAsync(cancellationToken);

        return lignes.Select(AvisMapper.AvisToDomain).ToList();
    }

    private IQueryable<AvisEntity> AvisNotesDeLAgence(int agenceId) =>
        _context.Avis
            .AsNoTracking()
            .Where(avis => avis.NbEtoiles != null
                           && avis.UtilisateurEvalue != null
                           && avis.UtilisateurEvalue.AgenceId == agenceId);
}
