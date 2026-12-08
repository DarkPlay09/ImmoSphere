using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Souscription et renouvellement de l'abonnement de l'agence (UC24, US 24.2 et 24.4) : le paiement est demandé
/// à la passerelle avant toute écriture ; un refus ne modifie rien. Le quota d'annonces suit seul, car il ne
/// dépend que de la souscription au statut « Actif ».
/// </summary>
public sealed class SouscriptionAgenceService : ISouscriptionAgenceService
{
    private const string OperationSouscription = "SOUSCRIPTION";
    private const string OperationRenouvellement = "RENOUVELLEMENT";

    private readonly IGestionAgenceRepository _gestionRepository;
    private readonly IAbonnementAgenceRepository _abonnementRepository;
    private readonly IPasserelleDePaiement _passerelle;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<SouscriptionAgenceService> _logger;

    public SouscriptionAgenceService(
        IGestionAgenceRepository gestionRepository,
        IAbonnementAgenceRepository abonnementRepository,
        IPasserelleDePaiement passerelle,
        TimeProvider timeProvider,
        ILogger<SouscriptionAgenceService> logger)
    {
        _gestionRepository = gestionRepository;
        _abonnementRepository = abonnementRepository;
        _passerelle = passerelle;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public bool SimulationDeRefusDisponible => _passerelle.SimulationDeRefusDisponible;

    public async Task SouscrireAsync(
        string identityUserId,
        int formuleId,
        SimulationPaiement simulation,
        CancellationToken cancellationToken)
    {
        int agenceId = await AccesGestionnaireAgence.GetAgenceIdAsync(_gestionRepository, identityUserId, cancellationToken);
        var formule = await _abonnementRepository.FindFormuleAsync(formuleId, cancellationToken)
            ?? throw new FormuleIntrouvableException();
        var (prix, dureeJours) = PeriodeFacturable(formule);
        var aujourdHui = AujourdHui();

        // Contrôle avant paiement : on ne fait pas payer une agence déjà couverte.
        if (await _abonnementRepository.FindSouscriptionActiveAsync(agenceId, aujourdHui, cancellationToken) is not null)
        {
            throw new AbonnementDejaActifException();
        }

        await PayerAsync(agenceId, formule.Id, prix, OperationSouscription, simulation, cancellationToken);

        var souscription = new NouvelleSouscription(agenceId, identityUserId, formule.Id, aujourdHui, aujourdHui.AddDays(dureeJours));
        if (!await _abonnementRepository.CreerSouscriptionSiAucuneActiveAsync(souscription, cancellationToken))
        {
            throw new AbonnementDejaActifException();
        }
    }

    public async Task RenouvelerAsync(string identityUserId, SimulationPaiement simulation, CancellationToken cancellationToken)
    {
        int agenceId = await AccesGestionnaireAgence.GetAgenceIdAsync(_gestionRepository, identityUserId, cancellationToken);
        var souscription = await _abonnementRepository.FindSouscriptionARenouvelerAsync(agenceId, AujourdHui(), cancellationToken)
            ?? throw new AucunAbonnementActifException();
        var (prix, dureeJours) = PeriodeFacturable(souscription.Formule);
        if (souscription.DateFin is not { } dateFin)
        {
            throw new FormuleNonSouscriptibleException();
        }

        await PayerAsync(agenceId, souscription.Formule.Id, prix, OperationRenouvellement, simulation, cancellationToken);

        // Le renouvellement prolonge la période en cours : les jours restants ne sont pas perdus.
        if (!await _abonnementRepository.ProlongerSouscriptionAsync(souscription.Id, dateFin, dateFin.AddDays(dureeJours), cancellationToken))
        {
            throw new SouscriptionModifieeException();
        }
    }

    /// <summary>Prix et durée nécessaires pour facturer une période ; refuse une formule incomplète.</summary>
    private static (decimal Prix, int DureeJours) PeriodeFacturable(FormuleAbonnement formule) =>
        formule is { Prix: { } prix, DureeJours: { } duree } && prix >= 0 && duree > 0
            ? (prix, duree)
            : throw new FormuleNonSouscriptibleException();

    /// <summary>
    /// Demande le paiement et journalise son issue (agence, formule, opération), sans aucune donnée personnelle.
    /// Une formule gratuite n'a rien à payer : la passerelle n'est pas appelée, un refus simulé est donc ignoré (I3).
    /// </summary>
    private async Task PayerAsync(
        int agenceId,
        int formuleId,
        decimal prix,
        string operation,
        SimulationPaiement simulation,
        CancellationToken cancellationToken)
    {
        if (prix == 0)
        {
            _logger.LogInformation(
                "Abonnement gratuit {Operation} sans paiement : agence {AgenceId}, formule {FormuleId}",
                operation,
                agenceId,
                formuleId);
            return;
        }

        string reference = $"{operation}-AGENCE-{agenceId}-FORMULE-{formuleId}-{AujourdHui():yyyyMMdd}";
        var resultat = await _passerelle.DemanderPaiementAsync(new DemandePaiement(prix, reference, simulation), cancellationToken);

        _logger.LogInformation(
            "Paiement d'abonnement {Operation} : agence {AgenceId}, formule {FormuleId}, résultat {Resultat}",
            operation,
            agenceId,
            formuleId,
            resultat);

        if (resultat == ResultatPaiement.Refuse)
        {
            throw new PaiementRefuseException();
        }
    }

    private DateOnly AujourdHui() => DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
}
