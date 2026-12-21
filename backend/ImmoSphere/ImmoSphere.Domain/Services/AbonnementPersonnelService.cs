using ImmoSphere.Domain.Core.Abonnement;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Abonnement Premium d'un propriétaire particulier sans agence (A5) : mêmes règles métier que l'agence
/// (Plus ou Premium, paiement simulé, renouvellement +1 mois, résiliation immédiate).
/// </summary>
public sealed class AbonnementPersonnelService : IAbonnementPersonnelService
{
    private const string OperationSouscription = "SOUSCRIPTION";
    private const string OperationRenouvellement = "RENOUVELLEMENT";

    private readonly IAbonnementPersonnelRepository _repository;
    private readonly IPasserelleDePaiement _passerelle;
    private readonly ConfigurationAnnonces _configuration;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<AbonnementPersonnelService> _logger;

    public AbonnementPersonnelService(
        IAbonnementPersonnelRepository repository,
        IPasserelleDePaiement passerelle,
        ConfigurationAnnonces configuration,
        TimeProvider timeProvider,
        ILogger<AbonnementPersonnelService> logger)
    {
        _repository = repository;
        _passerelle = passerelle;
        _configuration = configuration;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public bool SimulationDeRefusDisponible => _passerelle.SimulationDeRefusDisponible;

    public async Task<AbonnementPersonnel> GetAbonnementAsync(string identityUserId, CancellationToken cancellationToken)
    {
        int utilisateurId = await ResolveParticulierIdAsync(identityUserId, cancellationToken);
        return await BuildAbonnementAsync(utilisateurId, AujourdHui(), cancellationToken);
    }

    public async Task<IReadOnlyList<FormuleAbonnementDisponible>> GetFormulesAsync(
        string identityUserId,
        CancellationToken cancellationToken)
    {
        int utilisateurId = await ResolveParticulierIdAsync(identityUserId, cancellationToken);
        var souscriptionActive = await _repository.FindSouscriptionActiveUtilisateurAsync(
            utilisateurId,
            AujourdHui(),
            cancellationToken);
        var formules = await _repository.GetFormulesAsync(cancellationToken);

        return formules
            .Where(f => RegleAbonnementAgence.EstFormuleProposee(f.Nom))
            .OrderBy(f => f.Prix)
            .Select(f => new FormuleAbonnementDisponible(
                f.Id,
                f.Nom,
                f.DureeJours,
                RegleAbonnementAgence.LimiteAnnoncesCompte(_configuration, estMembreAgence: false, f.Nom),
                EstFormuleActuelle(f, souscriptionActive),
                f.Prix,
                RegleAbonnementAgence.Fonctionnalites(_configuration, f.Nom)))
            .ToList();
    }

    public async Task<AbonnementPersonnel> SouscrireAsync(
        string identityUserId,
        int formuleId,
        SimulationPaiement simulation,
        CancellationToken cancellationToken)
    {
        int utilisateurId = await ResolveParticulierIdAsync(identityUserId, cancellationToken);
        var formule = await _repository.FindFormuleAsync(formuleId, cancellationToken)
            ?? throw new FormuleIntrouvableException();
        if (!RegleAbonnementAgence.EstFormuleProposee(formule.Nom))
        {
            throw new FormuleNonSouscriptibleException();
        }

        var (prix, dureeJours) = PeriodeFacturable(formule);
        var aujourdHui = AujourdHui();

        if (await _repository.FindSouscriptionActiveUtilisateurAsync(utilisateurId, aujourdHui, cancellationToken) is not null)
        {
            throw new AbonnementDejaActifException();
        }

        await PayerAsync(new CheckoutAbonnement(identityUserId, false, utilisateurId, formule, null, null),
            prix, OperationSouscription, simulation, cancellationToken);

        var dateFin = RegleAbonnementAgence.AjouterPeriode(aujourdHui, dureeJours);
        var nouvelle = new NouvelleSouscriptionPersonnelle(utilisateurId, formule.Id, aujourdHui, dateFin);
        if (!await _repository.CreerSouscriptionSiAucuneActiveAsync(nouvelle, cancellationToken))
        {
            throw new AbonnementDejaActifException();
        }

        return await BuildAbonnementAsync(utilisateurId, aujourdHui, cancellationToken);
    }

    public async Task<AbonnementPersonnel> RenouvelerAsync(
        string identityUserId,
        SimulationPaiement simulation,
        CancellationToken cancellationToken)
    {
        int utilisateurId = await ResolveParticulierIdAsync(identityUserId, cancellationToken);
        var aujourdHui = AujourdHui();
        var souscription = await _repository.FindSouscriptionARenouvelerAsync(utilisateurId, aujourdHui, cancellationToken)
            ?? throw new AucunAbonnementActifException();
        var (prix, dureeJours) = PeriodeFacturable(souscription.Formule);
        if (souscription.DateFin is not { } dateFin)
        {
            throw new FormuleNonSouscriptibleException();
        }

        await PayerAsync(new CheckoutAbonnement(identityUserId, false, utilisateurId, souscription.Formule, souscription.Id, dateFin),
            prix, OperationRenouvellement, simulation, cancellationToken);

        var nouvelleDateFin = RegleAbonnementAgence.AjouterPeriode(dateFin, dureeJours);
        if (!await _repository.ProlongerSouscriptionAsync(souscription.Id, dateFin, nouvelleDateFin, cancellationToken))
        {
            throw new SouscriptionModifieeException();
        }

        return await BuildAbonnementAsync(utilisateurId, aujourdHui, cancellationToken);
    }

    public async Task<AbonnementPersonnel> ResilierAsync(string identityUserId, CancellationToken cancellationToken)
    {
        int utilisateurId = await ResolveParticulierIdAsync(identityUserId, cancellationToken);
        var aujourdHui = AujourdHui();

        var resultat = await _repository.ResilierSouscriptionActiveAsync(utilisateurId, aujourdHui, cancellationToken);
        if (resultat == ResultatResiliationSouscription.DejaResiliee)
        {
            throw new AbonnementDejaResilieException();
        }

        if (resultat == ResultatResiliationSouscription.AucuneSouscriptionActive)
        {
            throw new AucunAbonnementActifException();
        }

        return await BuildAbonnementAsync(utilisateurId, aujourdHui, cancellationToken);
    }

    private async Task<int> ResolveParticulierIdAsync(string identityUserId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identityUserId);

        var compte = await _repository.FindCompteAsync(identityUserId, cancellationToken)
            ?? throw new CompteUtilisateurIntrouvableException();
        if (compte.AgenceId is not null)
        {
            throw new AbonnementPersonnelReserveAuxParticuliersException();
        }

        return compte.UtilisateurId;
    }

    private async Task<AbonnementPersonnel> BuildAbonnementAsync(
        int utilisateurId,
        DateOnly aujourdHui,
        CancellationToken cancellationToken)
    {
        var souscription = await _repository.FindSouscriptionActiveUtilisateurAsync(utilisateurId, aujourdHui, cancellationToken)
            ?? await _repository.FindSouscriptionResilieeUtilisateurAsync(utilisateurId, aujourdHui, cancellationToken);
        int annoncesPubliees = await _repository.CountAnnoncesPublieesActivesUtilisateurAsync(utilisateurId, cancellationToken);

        string? formuleActive = souscription is { EstActive: true } ? souscription.NomFormule : null;
        return new AbonnementPersonnel(
            souscription,
            RegleAbonnementAgence.LimiteAnnoncesCompte(_configuration, estMembreAgence: false, formuleActive),
            annoncesPubliees,
            RegleAbonnementAgence.Fonctionnalites(_configuration, formuleActive),
            RegleAbonnementAgence.LimiteAnnoncesCompte(_configuration, estMembreAgence: false, null)!.Value);
    }

    private async Task PayerAsync(
        CheckoutAbonnement checkout,
        decimal prix,
        string operation,
        SimulationPaiement simulation,
        CancellationToken cancellationToken)
    {
        int utilisateurId = checkout.CompteId;
        int formuleId = checkout.Formule.Id;
        string reference = $"{operation}-PARTICULIER-{utilisateurId}-FORMULE-{formuleId}-{AujourdHui():yyyyMMdd}";
        var resultat = await _passerelle.DemanderPaiementAsync(new DemandePaiement(prix, reference, simulation) { Checkout = checkout }, cancellationToken);

        _logger.LogInformation(
            "Paiement d'abonnement particulier {Operation} : utilisateur {UtilisateurId}, formule {FormuleId}, résultat {Resultat}",
            operation,
            utilisateurId,
            formuleId,
            resultat);

        if (resultat != ResultatPaiement.Confirme)
        {
            throw new PaiementRefuseException();
        }
    }

    private static (decimal Prix, int DureeJours) PeriodeFacturable(FormuleAbonnement formule) =>
        formule is { Prix: { } prix, DureeJours: { } duree } && prix > 0 && duree > 0
            ? (prix, duree)
            : throw new FormuleNonSouscriptibleException();

    private static bool EstFormuleActuelle(FormuleAbonnement formule, SouscriptionAgence? souscriptionActive)
    {
        if (souscriptionActive is not { EstActive: true })
        {
            return false;
        }

        if (RegleAbonnementAgence.EstFormulePremium(formule.Nom)
            && RegleAbonnementAgence.EstFormulePremium(souscriptionActive.NomFormule))
        {
            return true;
        }

        return souscriptionActive.FormuleId.HasValue
            ? souscriptionActive.FormuleId.Value == formule.Id
            : string.Equals(souscriptionActive.NomFormule, formule.Nom, StringComparison.OrdinalIgnoreCase);
    }

    private DateOnly AujourdHui() => DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
}
