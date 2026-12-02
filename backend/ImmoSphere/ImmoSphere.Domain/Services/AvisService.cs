using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>Avis d'une agence (reçus par ses agents) ou du vendeur d'un bien, et note moyenne calculée à partir de ces avis (UC9).</summary>
public class AvisService : IAvisService
{
    private static readonly StatistiquesAvis AucuneStatistique = new(null, []);
    private static readonly IReadOnlyList<AvisAgence> AucunAvis = [];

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

        return await LirePageAsync(
            page,
            taillePage,
            () => _avisRepository.GetStatistiquesByAgenceAsync(agenceId, cancellationToken),
            offset => _avisRepository.GetPageByAgenceAsync(agenceId, offset, taillePage, cancellationToken));
    }

    public async Task<PageAvis> GetByBienAsync(
        int bienId,
        int page,
        int taillePage,
        CancellationToken cancellationToken = default)
    {
        ValiderPagination(page, taillePage);

        var vendeur = await _avisRepository.FindVendeurDuBienPublieAsync(bienId, cancellationToken)
                      ?? throw new BienNotFoundException(bienId);

        if (vendeur.VendeurId is not int vendeurId)
        {
            // Annonce sans annonceur : aucun avis, donc aucune note.
            return await LirePageAsync(
                page,
                taillePage,
                () => Task.FromResult(AucuneStatistique),
                _ => Task.FromResult(AucunAvis));
        }

        return await LirePageAsync(
            page,
            taillePage,
            () => _avisRepository.GetStatistiquesByUtilisateurAsync(vendeurId, cancellationToken),
            offset => _avisRepository.GetPageByUtilisateurAsync(vendeurId, offset, taillePage, cancellationToken));
    }

    /// <summary>Résumé de tous les avis, puis la page demandée (non lue au-delà de la dernière page).</summary>
    private static async Task<PageAvis> LirePageAsync(
        int page,
        int taillePage,
        Func<Task<StatistiquesAvis>> lireStatistiques,
        Func<int, Task<IReadOnlyList<AvisAgence>>> lireAvis)
    {
        var resume = Resumer(await lireStatistiques());

        // En long : une page très grande ne doit pas déborder ; au-delà de la dernière page, aucun avis.
        long offset = (long)(page - 1) * taillePage;
        IReadOnlyList<AvisAgence> avis = offset >= resume.NombreAvis ? AucunAvis : await lireAvis((int)offset);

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
