using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Domain.Tests.Services;

/// <summary>Souscription et renouvellement payants de l'abonnement de l'agence (UC24, US 24.2 et 24.4).</summary>
[TestClass]
public sealed class SouscriptionAgenceServiceTest
{
    private const string Gestionnaire = "identity-gestionnaire";
    private const string AgentSimple = "identity-agent";
    private const int AgenceId = 1;
    private const int FormulePremiumId = 2;
    private static readonly DateOnly Aujourdhui = new(2026, 12, 4);
    private static readonly DateTimeOffset Maintenant = new(2026, 12, 4, 23, 30, 0, TimeSpan.Zero);
    private static readonly FormuleAbonnement Premium = new(FormulePremiumId, "Premium", 30, 10m);

    private FakeGestionAgenceRepository _gestion = null!;
    private FakeAbonnementAgenceRepository _abonnements = null!;
    private FakePasserelle _passerelle = null!;
    private SouscriptionAgenceService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _gestion = new FakeGestionAgenceRepository();
        _gestion.Gestionnaires[Gestionnaire] = new GestionnaireAgence(true, AgenceId);
        _gestion.Gestionnaires[AgentSimple] = new GestionnaireAgence(false, AgenceId);
        _abonnements = new FakeAbonnementAgenceRepository();
        _abonnements.Formules[FormulePremiumId] = Premium;
        _passerelle = new FakePasserelle();
        _service = new SouscriptionAgenceService(
            _gestion,
            _abonnements,
            _passerelle,
            new FixedTimeProvider(Maintenant),
            NullLogger<SouscriptionAgenceService>.Instance);
    }

    [TestMethod]
    public async Task CheckoutShouldNotGrantRightsUntilPaymentIsConfirmed()
    {
        _passerelle.EnAttente = true;
        await Assert.ThrowsExactlyAsync<PaiementEnAttenteException>(
            () => _service.SouscrireAsync(Gestionnaire, FormulePremiumId, SimulationPaiement.Acceptation, CancellationToken.None));
        Assert.IsNull(_abonnements.SouscriptionCreee);
        Assert.AreEqual(new CheckoutAbonnement(Gestionnaire, true, AgenceId, Premium, null, null),
            _passerelle.Demande?.Checkout);

        var fin = new DateOnly(2027, 1, 15);
        _abonnements.SouscriptionARenouveler = new SouscriptionARenouveler(7, Premium, fin);
        await Assert.ThrowsExactlyAsync<PaiementEnAttenteException>(
            () => _service.RenouvelerAsync(Gestionnaire, SimulationPaiement.Acceptation, CancellationToken.None));
        Assert.IsNull(_abonnements.Prolongation);
        Assert.AreEqual(new CheckoutAbonnement(Gestionnaire, true, AgenceId, Premium, 7, fin),
            _passerelle.Demande?.Checkout);
    }

    [TestMethod]
    public async Task SubscribeShouldPayThePlanPriceThenCreateActiveSubscriptionFromTodayForOneMonth()
    {
        await _service.SouscrireAsync(Gestionnaire, FormulePremiumId, SimulationPaiement.Acceptation, CancellationToken.None);

        Assert.AreEqual(10m, _passerelle.Demande?.Montant);
        Assert.AreEqual(SimulationPaiement.Acceptation, _passerelle.Demande?.Simulation);
        Assert.AreEqual(
            new NouvelleSouscription(AgenceId, Gestionnaire, FormulePremiumId, Aujourdhui, new DateOnly(2027, 1, 4)),
            _abonnements.SouscriptionCreee);
    }

    [TestMethod]
    public async Task SubscribeWhenAnActiveSubscriptionCoversTodayShouldBeRefusedBeforePayment()
    {
        _abonnements.SouscriptionActive = new SouscriptionAgence("Premium (démo)", 30, null, new DateOnly(2027, 1, 1));

        await Assert.ThrowsExactlyAsync<AbonnementDejaActifException>(
            () => _service.SouscrireAsync(Gestionnaire, FormulePremiumId, SimulationPaiement.Acceptation, CancellationToken.None));

        Assert.IsNull(_passerelle.Demande);
        Assert.IsNull(_abonnements.SouscriptionCreee);
    }

    [TestMethod]
    public async Task SubscribeLosingTheRaceToAConcurrentSubscriptionShouldReportAlreadyActive()
    {
        _abonnements.CreationReussie = false;

        await Assert.ThrowsExactlyAsync<AbonnementDejaActifException>(
            () => _service.SouscrireAsync(Gestionnaire, FormulePremiumId, SimulationPaiement.Acceptation, CancellationToken.None));
    }

    [TestMethod]
    public async Task SubscribeToUnknownPlanShouldThrowNotFoundWithoutPayment()
    {
        await Assert.ThrowsExactlyAsync<FormuleIntrouvableException>(
            () => _service.SouscrireAsync(Gestionnaire, 99, SimulationPaiement.Acceptation, CancellationToken.None));

        Assert.IsNull(_passerelle.Demande);
    }

    [TestMethod]
    public async Task SubscribeToPlanWithoutPriceOrDurationOrLegacyFreePlanShouldBeRefused()
    {
        _abonnements.Formules[3] = new FormuleAbonnement(3, "Premium", 30);
        _abonnements.Formules[4] = new FormuleAbonnement(4, "Premium", null, 10m);
        _abonnements.Formules[5] = new FormuleAbonnement(5, "Découverte (démo)", 30, 0m);

        await Assert.ThrowsExactlyAsync<FormuleNonSouscriptibleException>(
            () => _service.SouscrireAsync(Gestionnaire, 3, SimulationPaiement.Acceptation, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<FormuleNonSouscriptibleException>(
            () => _service.SouscrireAsync(Gestionnaire, 4, SimulationPaiement.Acceptation, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<FormuleNonSouscriptibleException>(
            () => _service.SouscrireAsync(Gestionnaire, 5, SimulationPaiement.Acceptation, CancellationToken.None));
        Assert.IsNull(_passerelle.Demande);
    }

    [TestMethod]
    public async Task DeclinedPaymentShouldCreateNothing()
    {
        _passerelle.Resultat = ResultatPaiement.Refuse;

        await Assert.ThrowsExactlyAsync<PaiementRefuseException>(
            () => _service.SouscrireAsync(Gestionnaire, FormulePremiumId, SimulationPaiement.Refus, CancellationToken.None));

        Assert.AreEqual(SimulationPaiement.Refus, _passerelle.Demande?.Simulation);
        Assert.IsNull(_abonnements.SouscriptionCreee);
    }

    [TestMethod]
    public async Task NonManagerShouldBeRefusedBeforeAnyPayment()
    {
        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.SouscrireAsync(AgentSimple, FormulePremiumId, SimulationPaiement.Acceptation, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.RenouvelerAsync(AgentSimple, SimulationPaiement.Acceptation, CancellationToken.None));

        Assert.IsNull(_passerelle.Demande);
    }

    [TestMethod]
    public async Task RenewShouldExtendByOneMonthFromThePreviousEndDateWithoutLosingRemainingDays()
    {
        _abonnements.SouscriptionARenouveler = new SouscriptionARenouveler(7, Premium, new DateOnly(2027, 1, 10));

        await _service.RenouvelerAsync(Gestionnaire, SimulationPaiement.Acceptation, CancellationToken.None);

        Assert.AreEqual(10m, _passerelle.Demande?.Montant);
        Assert.AreEqual((7, new DateOnly(2027, 1, 10), new DateOnly(2027, 2, 10)), _abonnements.Prolongation);
        Assert.AreEqual((AgenceId, Aujourdhui), _abonnements.LectureRenouvellement);
    }

    [TestMethod]
    public async Task RenewWithoutActiveSubscriptionShouldThrowConflictWithoutPayment()
    {
        await Assert.ThrowsExactlyAsync<AucunAbonnementActifException>(
            () => _service.RenouvelerAsync(Gestionnaire, SimulationPaiement.Acceptation, CancellationToken.None));

        Assert.IsNull(_passerelle.Demande);
    }

    [TestMethod]
    public async Task RenewOfSubscriptionWithoutEndDateShouldBeRefused()
    {
        _abonnements.SouscriptionARenouveler = new SouscriptionARenouveler(7, Premium, null);

        await Assert.ThrowsExactlyAsync<FormuleNonSouscriptibleException>(
            () => _service.RenouvelerAsync(Gestionnaire, SimulationPaiement.Acceptation, CancellationToken.None));
    }

    [TestMethod]
    public async Task DeclinedRenewalShouldChangeNothing()
    {
        _abonnements.SouscriptionARenouveler = new SouscriptionARenouveler(7, Premium, new DateOnly(2027, 1, 10));
        _passerelle.Resultat = ResultatPaiement.Refuse;

        await Assert.ThrowsExactlyAsync<PaiementRefuseException>(
            () => _service.RenouvelerAsync(Gestionnaire, SimulationPaiement.Refus, CancellationToken.None));

        Assert.IsNull(_abonnements.Prolongation);
    }

    [TestMethod]
    public async Task RenewChangedConcurrentlyShouldThrowConflict()
    {
        _abonnements.SouscriptionARenouveler = new SouscriptionARenouveler(7, Premium, new DateOnly(2027, 1, 10));
        _abonnements.ProlongationReussie = false;

        await Assert.ThrowsExactlyAsync<SouscriptionModifieeException>(
            () => _service.RenouvelerAsync(Gestionnaire, SimulationPaiement.Acceptation, CancellationToken.None));
    }

    [TestMethod]
    public void SimulationAvailabilityShouldComeFromTheGateway()
    {
        Assert.IsFalse(_service.SimulationDeRefusDisponible);

        _passerelle.SimulationDeRefusDisponible = true;

        Assert.IsTrue(_service.SimulationDeRefusDisponible);
    }

    private sealed class FakePasserelle : IPasserelleDePaiement
    {
        public bool SimulationDeRefusDisponible { get; set; }
        public ResultatPaiement Resultat { get; set; } = ResultatPaiement.Confirme;
        public bool EnAttente { get; set; }
        public DemandePaiement? Demande { get; private set; }

        public Task<ResultatPaiement> DemanderPaiementAsync(DemandePaiement demande, CancellationToken cancellationToken)
        {
            Demande = demande;
            if (EnAttente) throw new PaiementEnAttenteException(new Uri("https://checkout.stripe.com/"));
            return Task.FromResult(Resultat);
        }
    }

    private sealed class FakeAbonnementAgenceRepository : IAbonnementAgenceRepository
    {
        public Dictionary<int, FormuleAbonnement> Formules { get; } = [];
        public SouscriptionAgence? SouscriptionActive { get; set; }
        public SouscriptionARenouveler? SouscriptionARenouveler { get; set; }
        public bool CreationReussie { get; set; } = true;
        public bool ProlongationReussie { get; set; } = true;
        public NouvelleSouscription? SouscriptionCreee { get; private set; }
        public (int, DateOnly, DateOnly)? Prolongation { get; private set; }
        public (int, DateOnly)? LectureRenouvellement { get; private set; }

        public Task<SouscriptionAgence?> FindSouscriptionActiveAsync(int agenceId, DateOnly date, CancellationToken cancellationToken) =>
            Task.FromResult(SouscriptionActive);

        public Task<FormuleAbonnement?> FindFormuleAsync(int formuleId, CancellationToken cancellationToken) =>
            Task.FromResult(Formules.GetValueOrDefault(formuleId));

        public Task<bool> CreerSouscriptionSiAucuneActiveAsync(NouvelleSouscription souscription, CancellationToken cancellationToken)
        {
            if (CreationReussie)
            {
                SouscriptionCreee = souscription;
            }

            return Task.FromResult(CreationReussie);
        }

        public Task<SouscriptionARenouveler?> FindSouscriptionARenouvelerAsync(int agenceId, DateOnly date, CancellationToken cancellationToken)
        {
            LectureRenouvellement = (agenceId, date);
            return Task.FromResult(SouscriptionARenouveler);
        }

        public Task<bool> ProlongerSouscriptionAsync(int souscriptionId, DateOnly dateFinLue, DateOnly nouvelleDateFin, CancellationToken cancellationToken)
        {
            if (ProlongationReussie)
            {
                Prolongation = (souscriptionId, dateFinLue, nouvelleDateFin);
            }

            return Task.FromResult(ProlongationReussie);
        }

        public Task<SouscriptionAgence?> FindSouscriptionResilieeAsync(int agenceId, DateOnly date, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<CapacitesAgence> GetCapacitesAsync(int agenceId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<FormuleAbonnement>> GetFormulesAsync(CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<ResultatResiliationSouscription> ResilierSouscriptionActiveAsync(int agenceId, DateOnly date, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class FakeGestionAgenceRepository : IGestionAgenceRepository
    {
        public Dictionary<string, GestionnaireAgence> Gestionnaires { get; } = [];

        public Task<GestionnaireAgence?> FindGestionnaireAsync(string identityUserId, CancellationToken cancellationToken) =>
            Task.FromResult(Gestionnaires.GetValueOrDefault(identityUserId));

        public Task<ProfilGestionAgence?> GetProfilAsync(int agenceId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> UpdateProfilAsync(int agenceId, ModificationProfilAgence modification, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<string?> ReplaceLogoAsync(int agenceId, string? chemin, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class FixedTimeProvider(DateTimeOffset maintenant) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => maintenant;
    }
}
