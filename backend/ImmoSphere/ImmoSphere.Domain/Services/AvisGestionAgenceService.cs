using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Avis clients de l'agence du gestionnaire (UC26, US 26.6). L'agence vient de l'utilisateur connecté.
/// Le résumé (moyenne, nombre, répartition) est lu par <see cref="IAvisService"/> : la note est donc
/// exactement celle de la page publique et de la liste des agences.
/// </summary>
public sealed class AvisGestionAgenceService : IAvisGestionAgenceService
{
    private readonly IGestionAgenceRepository _gestionRepository;
    private readonly IAvisGestionAgenceRepository _avisRepository;
    private readonly IAvisService _avisService;

    public AvisGestionAgenceService(
        IGestionAgenceRepository gestionRepository,
        IAvisGestionAgenceRepository avisRepository,
        IAvisService avisService)
    {
        _gestionRepository = gestionRepository;
        _avisRepository = avisRepository;
        _avisService = avisService;
    }

    public async Task<PageAvisGestionAgence> GetAvisAsync(
        string identityUserId,
        string? recherche,
        int page,
        int taillePage,
        CancellationToken cancellationToken)
    {
        int agenceId = await AccesGestionnaireAgence.GetAgenceIdAsync(_gestionRepository, identityUserId, cancellationToken);
        ValiderPagination(page, taillePage);
        string? texte = NormaliserRecherche(recherche);

        // Seul le résumé de la page publique est utilisé : la plus petite page possible suffit.
        var publique = await _avisService.GetByAgenceAsync(
            agenceId, PaginationAvis.PageMin, PaginationAvis.TailleMin, cancellationToken);

        // En long : une page très grande ne déborde pas, elle est simplement vide.
        int offset = (int)Math.Min((long)(page - 1) * taillePage, int.MaxValue);
        var resultat = await _avisRepository.RechercherAsync(
            agenceId, new RechercheAvisAgence(texte, offset, taillePage), cancellationToken);

        return new PageAvisGestionAgence
        {
            Resume = publique.Resume,
            Page = page,
            TaillePage = taillePage,
            NombreResultats = resultat.Total,
            Avis = resultat.Avis,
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

    private static string? NormaliserRecherche(string? recherche)
    {
        string? texte = string.IsNullOrWhiteSpace(recherche) ? null : recherche.Trim();
        if (texte?.Length > ReferentielAvisGestion.LongueurMaxRecherche)
        {
            throw new ProfilAgenceInvalideException(RegleProfilAgence.TexteTropLong, "La recherche est trop longue.");
        }

        return texte;
    }
}
