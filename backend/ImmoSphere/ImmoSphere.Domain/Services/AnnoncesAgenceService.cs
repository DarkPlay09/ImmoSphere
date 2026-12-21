using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Annonces de l'agence de l'agent gestionnaire (UC26, US 26.3) : celles de tous les agents de l'agence.
/// Même règle d'accès que les autres pages de l'espace : l'agence vient de l'utilisateur connecté.
/// </summary>
public sealed class AnnoncesAgenceService : IAnnoncesAgenceService
{
    private const int MoisParTrimestre = 3;

    private readonly IGestionAgenceRepository _gestionRepository;
    private readonly IAnnoncesAgenceRepository _annoncesRepository;
    private readonly TimeProvider _timeProvider;

    public AnnoncesAgenceService(
        IGestionAgenceRepository gestionRepository,
        IAnnoncesAgenceRepository annoncesRepository,
        TimeProvider timeProvider)
    {
        _gestionRepository = gestionRepository;
        _annoncesRepository = annoncesRepository;
        _timeProvider = timeProvider;
    }

    public async Task<PageAnnoncesAgence> ListAnnoncesAsync(
        string identityUserId,
        FiltresAnnoncesAgence filtres,
        CancellationToken cancellationToken)
    {
        var acces = await AccesGestionnaireAgence.GetAgentAsync(_gestionRepository, identityUserId, cancellationToken);
        var recherche = Valider(filtres);

        if (!acces.EstGestionnaire)
        {
            // L'agent simple ne peut voir que ses propres annonces : tout filtre par autre agent est ignoré.
            recherche = recherche with { AgentId = null };
        }
        else if (recherche.AgentId is int agentId
            && !await _annoncesRepository.IsAgentOfAgenceAsync(acces.AgenceId, agentId, cancellationToken))
        {
            // Un agent d'une autre agence (ou inexistant) est refusé : on ne liste jamais une autre agence.
            throw new ProfilAgenceInvalideException(RegleProfilAgence.ValeurInconnue, "Agent inconnu.");
        }

        var contexte = new ContexteAnnoncesAgence(acces.AgenceId, identityUserId, DebutTrimestreUtc(), acces.AgentLimiteId);
        return await _annoncesRepository.ListAnnoncesAsync(contexte, recherche, cancellationToken);
    }

    public async Task<StatutReattributionAnnonceAgence> ReattribuerAgentAsync(
        string identityUserId,
        int bienId,
        int nouvelAgentId,
        CancellationToken cancellationToken)
    {
        int agenceId = await AccesGestionnaireAgence.GetAgenceIdAsync(
            _gestionRepository, identityUserId, cancellationToken);

        if (bienId <= 0 || nouvelAgentId <= 0)
        {
            throw new ProfilAgenceInvalideException(RegleProfilAgence.ValeurInconnue, "Identifiant invalide.");
        }

        return await _annoncesRepository.ReattribuerAgentAsync(agenceId, bienId, nouvelAgentId, cancellationToken);
    }

    public async Task<StatutAnnulationVenteAgence> AnnulerVenteAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken)
    {
        var (agenceId, utilisateurId) = await AccesGestionnaireAgence.GetGestionnaireAsync(
            _gestionRepository, identityUserId, cancellationToken);

        if (bienId <= 0)
        {
            throw new ProfilAgenceInvalideException(RegleProfilAgence.ValeurInconnue, "Identifiant invalide.");
        }

        var maintenantUtc = _timeProvider.GetUtcNow().UtcDateTime;
        return await _annoncesRepository.AnnulerVenteAsync(agenceId, bienId, utilisateurId, maintenantUtc, cancellationToken);
    }

    private static RechercheAnnoncesAgence Valider(FiltresAnnoncesAgence filtres) => new(
        NormaliserTexte(filtres.Texte),
        IdentifiantPositif(filtres.AgentId),
        LireCode(filtres.Statut, ReferentielAnnoncesAgence.CodesStatut),
        IdentifiantPositif(filtres.TypeTransactionId),
        IdentifiantPositif(filtres.TypeBienId),
        LireCode(filtres.Tri, ReferentielAnnoncesAgence.CodesTri) ?? TriAnnoncesAgence.PlusRecentes,
        Math.Max(filtres.Page ?? 1, 1),
        Math.Clamp(filtres.TaillePage ?? ReferentielAnnoncesAgence.TaillePageParDefaut, 1, ReferentielAnnoncesAgence.TaillePageMax));

    private static string? NormaliserTexte(string? texte)
    {
        string? recherche = string.IsNullOrWhiteSpace(texte) ? null : texte.Trim();
        if (recherche?.Length > ReferentielAnnoncesAgence.LongueurMaxRecherche)
        {
            throw new ProfilAgenceInvalideException(RegleProfilAgence.TexteTropLong, "La recherche est trop longue.");
        }

        return recherche;
    }

    private static int? IdentifiantPositif(int? identifiant) => identifiant switch
    {
        null => null,
        > 0 => identifiant,
        _ => throw new ProfilAgenceInvalideException(RegleProfilAgence.ValeurInconnue, "Identifiant invalide."),
    };

    private static T? LireCode<T>(string? code, IReadOnlyDictionary<string, T> codes) where T : struct
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        return codes.TryGetValue(code.Trim(), out var valeur)
            ? valeur
            : throw new ProfilAgenceInvalideException(RegleProfilAgence.ValeurInconnue, "Valeur de filtre inconnue.");
    }

    /// <summary>Premier jour du trimestre civil en cours (UTC), pour « Vendus ce trimestre ».</summary>
    private DateTime DebutTrimestreUtc()
    {
        var maintenant = _timeProvider.GetUtcNow().UtcDateTime;
        int premierMois = (maintenant.Month - 1) / MoisParTrimestre * MoisParTrimestre + 1;
        return new DateTime(maintenant.Year, premierMois, 1, 0, 0, 0, DateTimeKind.Utc);
    }
}
