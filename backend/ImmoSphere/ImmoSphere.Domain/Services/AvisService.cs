using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>Avis d'une agence et note moyenne calculée à partir des avis de ses agents (UC9).</summary>
public class AvisService : IAvisService
{
    private readonly IAvisRepository _avisRepository;
    private readonly IAgenceRepository _agenceRepository;

    public AvisService(IAvisRepository avisRepository, IAgenceRepository agenceRepository)
    {
        _avisRepository = avisRepository;
        _agenceRepository = agenceRepository;
    }

    public async Task<PageAvis> GetByAgenceAsync(
        int agenceId,
        int page,
        int taillePage,
        CancellationToken cancellationToken = default)
    {
        ValiderPagination(page, taillePage);

        if (!await _agenceRepository.ExistsAsync(agenceId, cancellationToken))
        {
            throw new AgenceNotFoundException(agenceId);
        }

        var statistiques = await _avisRepository.GetStatistiquesByAgenceAsync(agenceId, cancellationToken);
        var resume = Resumer(statistiques);

        // En long : une page très grande ne doit pas déborder ; au-delà de la dernière page, aucun avis.
        long offset = (long)(page - 1) * taillePage;
        IReadOnlyList<AvisAgence> avis = offset >= resume.NombreAvis
            ? []
            : await _avisRepository.GetPageByAgenceAsync(agenceId, (int)offset, taillePage, cancellationToken);

        return new PageAvis
        {
            Resume = resume,
            Page = page,
            TaillePage = taillePage,
            Avis = avis,
        };
    }

    private static void ValiderPagination(int page, int taillePage)
    {
        if (page < PaginationAvis.PageMin)
        {
            throw new PaginationAvisInvalideException(
                ParametrePaginationAvis.Page,
                $"La page doit être un entier supérieur ou égal à {PaginationAvis.PageMin}.");
        }

        if (taillePage < PaginationAvis.TailleMin || taillePage > PaginationAvis.TailleMax)
        {
            throw new PaginationAvisInvalideException(
                ParametrePaginationAvis.TaillePage,
                $"La taille de page doit être un entier entre {PaginationAvis.TailleMin} et {PaginationAvis.TailleMax}.");
        }
    }

    /// <summary>Arrondit la moyenne et complète la répartition de la note maximale à la note minimale.</summary>
    private static ResumeAvis Resumer(StatistiquesAvis statistiques)
    {
        int nombreAvis = statistiques.Repartition.Sum(niveau => niveau.Nombre);

        var repartition = Enumerable
            .Range(RepartitionNote.NoteMin, RepartitionNote.NoteMax)
            .Reverse()
            .Select(note => new RepartitionNote(
                note,
                statistiques.Repartition.Where(niveau => niveau.Note == note).Sum(niveau => niveau.Nombre)))
            .ToList();

        return new ResumeAvis
        {
            NoteMoyenne = nombreAvis == 0 ? null : NoteMoyenne.Arrondir(statistiques.Moyenne),
            NombreAvis = nombreAvis,
            Repartition = repartition,
        };
    }
}
