using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Demandes de visite et rendez-vous de l'agence de l'agent gestionnaire (UC26, US 26.4 et 26.5) :
/// ceux de tous les biens annoncés par les agents de l'agence, jamais d'une autre agence.
/// </summary>
public sealed class RendezVousAgenceService : IRendezVousAgenceService
{
    private const int JoursParSemaine = 7;

    private readonly IGestionAgenceRepository _gestionRepository;
    private readonly IRendezVousAgenceRepository _rendezVousRepository;
    private readonly TimeProvider _timeProvider;

    public RendezVousAgenceService(
        IGestionAgenceRepository gestionRepository,
        IRendezVousAgenceRepository rendezVousRepository,
        TimeProvider timeProvider)
    {
        _gestionRepository = gestionRepository;
        _rendezVousRepository = rendezVousRepository;
        _timeProvider = timeProvider;
    }

    public async Task<PageRendezVousAgence> ListRendezVousAsync(
        string identityUserId,
        FiltresRendezVousAgence filtres,
        CancellationToken cancellationToken)
    {
        var acces = await AccesGestionnaireAgence.GetAgentAsync(_gestionRepository, identityUserId, cancellationToken);
        var recherche = Valider(filtres);

        if (!acces.EstGestionnaire)
        {
            // L'agent simple ne voit que les visites de ses propres biens : tout filtre par autre agent est ignoré.
            recherche = recherche with { AgentId = null };
        }
        else if (recherche.AgentId is int agentId
            && !await _rendezVousRepository.IsAgentOfAgenceAsync(acces.AgenceId, agentId, cancellationToken))
        {
            // Un agent d'une autre agence (ou inexistant) est refusé : on ne liste jamais une autre agence.
            throw new ProfilAgenceInvalideException(RegleProfilAgence.ValeurInconnue, "Agent inconnu.");
        }

        if (recherche.BienId is int bienId
            && !await _rendezVousRepository.IsBienOfAgenceAsync(acces.AgenceId, bienId, cancellationToken))
        {
            throw new ProfilAgenceInvalideException(RegleProfilAgence.ValeurInconnue, "Bien inconnu.");
        }

        var contexte = new ContexteRendezVousAgence(
            acces.AgenceId,
            identityUserId,
            CalculerBornes(recherche.Periode),
            acces.AgentLimiteId);
        return await _rendezVousRepository.ListRendezVousAsync(contexte, recherche, cancellationToken);
    }

    public async Task<int> CompterModificationsEnAttenteAsync(string identityUserId, CancellationToken cancellationToken)
    {
        var acces = await AccesGestionnaireAgence.GetAgentAsync(_gestionRepository, identityUserId, cancellationToken);
        var maintenantUtc = _timeProvider.GetUtcNow().UtcDateTime;
        return await _rendezVousRepository.CompterModificationsEnAttenteAsync(
            acces.AgenceId,
            maintenantUtc,
            cancellationToken,
            acces.AgentLimiteId);
    }

    private static RechercheRendezVousAgence Valider(FiltresRendezVousAgence filtres) => new(
        NormaliserTexte(filtres.Texte),
        IdentifiantPositif(filtres.AgentId),
        IdentifiantPositif(filtres.BienId),
        LireCode(filtres.Statut, ReferentielRendezVousAgence.CodesStatut),
        LireCode(filtres.Periode, ReferentielRendezVousAgence.CodesPeriode),
        Math.Max(filtres.Page ?? 1, 1),
        Math.Clamp(filtres.TaillePage ?? ReferentielRendezVousAgence.TaillePageParDefaut, 1, ReferentielRendezVousAgence.TaillePageMax));

    private static string? NormaliserTexte(string? texte)
    {
        string? recherche = string.IsNullOrWhiteSpace(texte) ? null : texte.Trim();
        if (recherche?.Length > ReferentielRendezVousAgence.LongueurMaxRecherche)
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

    private BornesTemporellesRendezVous CalculerBornes(PeriodeRendezVousAgence? periode)
    {
        var maintenantUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var debutSemaineUtc = DebutSemaineUtc(maintenantUtc);
        var finSemaineUtc = debutSemaineUtc.AddDays(JoursParSemaine);

        var (debutPeriode, finPeriode) = periode switch
        {
            PeriodeRendezVousAgence.CetteSemaine => (debutSemaineUtc, finSemaineUtc),
            PeriodeRendezVousAgence.CeMois => BornesMoisUtc(maintenantUtc, 0),
            PeriodeRendezVousAgence.MoisProchain => BornesMoisUtc(maintenantUtc, 1),
            _ => ((DateTime?)null, (DateTime?)null),
        };

        return new BornesTemporellesRendezVous(maintenantUtc, finSemaineUtc, debutPeriode, finPeriode);
    }

    /// <summary>Lundi 00:00 UTC de la semaine ISO en cours.</summary>
    private static DateTime DebutSemaineUtc(DateTime dateUtc)
    {
        int decallage = ((int)dateUtc.DayOfWeek + 6) % JoursParSemaine;
        return new DateTime(dateUtc.Year, dateUtc.Month, dateUtc.Day, 0, 0, 0, DateTimeKind.Utc).AddDays(-decallage);
    }

    private static (DateTime? Debut, DateTime? Fin) BornesMoisUtc(DateTime dateUtc, int decalageMois)
    {
        var debut = new DateTime(dateUtc.Year, dateUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(decalageMois);
        return (debut, debut.AddMonths(1));
    }
}
