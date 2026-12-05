using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Avis clients et réponses officielles de l'agence du gestionnaire (UC26, US 26.6 + UC23).
/// L'agence vient toujours de l'utilisateur connecté. Le résumé (moyenne, nombre, répartition) est lu par
/// <see cref="IAvisService"/> : la note est donc exactement celle de la page publique et de la liste des agences.
/// </summary>
public sealed class AvisGestionAgenceService : IAvisGestionAgenceService
{
    private readonly IGestionAgenceRepository _gestionRepository;
    private readonly IAvisGestionAgenceRepository _avisRepository;
    private readonly IAvisService _avisService;
    private readonly TimeProvider _timeProvider;

    public AvisGestionAgenceService(
        IGestionAgenceRepository gestionRepository,
        IAvisGestionAgenceRepository avisRepository,
        IAvisService avisService,
        TimeProvider? timeProvider = null)
    {
        _gestionRepository = gestionRepository;
        _avisRepository = avisRepository;
        _avisService = avisService;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<PageAvisGestionAgence> GetAvisAsync(
        string identityUserId,
        string? recherche,
        string? statut,
        int page,
        int taillePage,
        CancellationToken cancellationToken)
    {
        int agenceId = await AccesGestionnaireAgence.GetAgenceIdAsync(_gestionRepository, identityUserId, cancellationToken);
        ValiderPagination(page, taillePage);
        string? texte = NormaliserRecherche(recherche);
        var statutFiltre = ParserStatut(statut);

        // Seul le résumé de la page publique est utilisé : la plus petite page possible suffit.
        var publique = await _avisService.GetByAgenceAsync(
            agenceId, PaginationAvis.PageMin, PaginationAvis.TailleMin, cancellationToken);

        int nombreReponses = publique.Resume.NombreAvis == 0
            ? 0
            : await _avisRepository.CompterAvisRepondusAsync(agenceId, cancellationToken);

        // En long : une page très grande ne déborde pas, elle est simplement vide.
        int offset = (int)Math.Min((long)(page - 1) * taillePage, int.MaxValue);
        var resultat = await _avisRepository.RechercherAsync(
            agenceId, new RechercheAvisAgence(texte, offset, taillePage, statutFiltre), cancellationToken);

        return new PageAvisGestionAgence
        {
            Resume = publique.Resume,
            Engagement = EngagementAvis.Calculer(publique.Resume.NombreAvis, nombreReponses),
            Page = page,
            TaillePage = taillePage,
            NombreResultats = resultat.Total,
            Avis = resultat.Avis,
        };
    }

    public async Task<ReponseAvis> PublierReponseAsync(
        string identityUserId,
        int avisId,
        string? texte,
        CancellationToken cancellationToken)
    {
        int agenceId = await AccesGestionnaireAgence.GetAgenceIdAsync(_gestionRepository, identityUserId, cancellationToken);
        string texteValide = NormaliserReponse(texte);
        if (avisId <= 0)
        {
            throw new AvisAgenceIntrouvableException(avisId);
        }

        DateTime maintenantUtc = _timeProvider.GetUtcNow().UtcDateTime;
        return await _avisRepository.PublierReponseAsync(
            agenceId, avisId, identityUserId, texteValide, maintenantUtc, cancellationToken);
    }

    public async Task<ReponseAvis> ModifierReponseAsync(
        string identityUserId,
        int avisId,
        string? texte,
        CancellationToken cancellationToken)
    {
        int agenceId = await AccesGestionnaireAgence.GetAgenceIdAsync(_gestionRepository, identityUserId, cancellationToken);
        string texteValide = NormaliserReponse(texte);
        if (avisId <= 0)
        {
            throw new AvisAgenceIntrouvableException(avisId);
        }

        DateTime maintenantUtc = _timeProvider.GetUtcNow().UtcDateTime;
        return await _avisRepository.ModifierReponseAsync(
            agenceId, avisId, identityUserId, texteValide, maintenantUtc, cancellationToken);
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

    private static StatutReponseAvis ParserStatut(string? statut)
    {
        if (!ReferentielAvisGestion.TryParseStatut(statut, out var resultat))
        {
            throw new ProfilAgenceInvalideException(RegleProfilAgence.ValeurInconnue, "Le filtre d'état des avis est inconnu.");
        }

        return resultat;
    }

    private static string NormaliserReponse(string? texte)
    {
        string nettoye = texte?.Trim() ?? string.Empty;
        if (nettoye.Length == 0)
        {
            throw new ReponseAvisInvalideException(
                RegleReponseAvis.TexteRequis,
                "Le texte de la réponse est obligatoire.");
        }

        if (nettoye.Length > ReferentielAvisGestion.LongueurMaxReponse)
        {
            throw new ReponseAvisInvalideException(
                RegleReponseAvis.TexteTropLong,
                $"La réponse ne peut pas dépasser {ReferentielAvisGestion.LongueurMaxReponse} caractères.");
        }

        return nettoye;
    }
}
