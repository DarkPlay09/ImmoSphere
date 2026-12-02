using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Mappers;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Avis reçus, notés uniquement : ceux d'une agence (reçus par ses agents, <c>avis.id_utilisateur_evalue</c> →
/// <c>utilisateur.id_agence</c>, comme la note de la liste des agences, <see cref="AgenceRepository"/>)
/// ou ceux d'un utilisateur (le vendeur d'un bien). Mêmes agrégats, même tri et même projection pour les deux.
/// </summary>
public class AvisRepository : IAvisRepository
{
    private readonly ApplicationDbContext _context;

    public AvisRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<StatistiquesAvis> GetStatistiquesByAgenceAsync(
        int agenceId,
        CancellationToken cancellationToken = default) =>
        StatistiquesAsync(AvisNotesDeLAgence(agenceId), cancellationToken);

    public Task<IReadOnlyList<AvisAgence>> GetPageByAgenceAsync(
        int agenceId,
        int offset,
        int count,
        CancellationToken cancellationToken = default) =>
        PageAsync(AvisNotesDeLAgence(agenceId), offset, count, cancellationToken);

    public Task<StatistiquesAvis> GetStatistiquesByUtilisateurAsync(
        int utilisateurId,
        CancellationToken cancellationToken = default) =>
        StatistiquesAsync(AvisNotesDeLUtilisateur(utilisateurId), cancellationToken);

    public Task<IReadOnlyList<AvisAgence>> GetPageByUtilisateurAsync(
        int utilisateurId,
        int offset,
        int count,
        CancellationToken cancellationToken = default) =>
        PageAsync(AvisNotesDeLUtilisateur(utilisateurId), offset, count, cancellationToken);

    public Task<VendeurBien?> FindVendeurDuBienPublieAsync(int bienId, CancellationToken cancellationToken = default) =>
        _context.Biens
            .AsNoTracking()
            .Where(bien => bien.Id == bienId &&
                           bien.StatutPublication == StatutAnnonce.Publiee)
            .Select(bien => new VendeurBien(bien.AnnonceurId))
            .FirstOrDefaultAsync(cancellationToken);

    private static async Task<StatistiquesAvis> StatistiquesAsync(
        IQueryable<AvisEntity> avisNotes,
        CancellationToken cancellationToken)
    {
        double? moyenne = await avisNotes.AverageAsync(avis => (double?)avis.NbEtoiles, cancellationToken);

        // Un seul GROUP BY : nombre d'avis par note présente (au plus 5 lignes).
        var repartition = await avisNotes
            .GroupBy(avis => avis.NbEtoiles!.Value)
            .Select(groupe => new RepartitionNote(groupe.Key, groupe.Count()))
            .ToListAsync(cancellationToken);

        return new StatistiquesAvis(moyenne, repartition);
    }

    private static async Task<IReadOnlyList<AvisAgence>> PageAsync(
        IQueryable<AvisEntity> avisNotes,
        int offset,
        int count,
        CancellationToken cancellationToken)
    {
        var lignes = await avisNotes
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
        AvisNotes().Where(avis => avis.UtilisateurEvalue != null && avis.UtilisateurEvalue.AgenceId == agenceId);

    private IQueryable<AvisEntity> AvisNotesDeLUtilisateur(int utilisateurId) =>
        AvisNotes().Where(avis => avis.UtilisateurEvalueId == utilisateurId);

    private IQueryable<AvisEntity> AvisNotes() =>
        _context.Avis
            .AsNoTracking()
            .Where(avis => avis.NbEtoiles != null);
}
