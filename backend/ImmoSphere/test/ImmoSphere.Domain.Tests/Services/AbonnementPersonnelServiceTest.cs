using ImmoSphere.Domain.Core.Abonnement;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public sealed class AbonnementPersonnelServiceTest
{
    private const string Particulier = "identity-particulier";
    private const string AgentAgence = "identity-agent";
    private const int UtilisateurId = 42;
    private const int FormulePremiumId = 10;
    private static readonly DateOnly Aujourdhui = new(2026, 12, 4);
    private static readonly DateTimeOffset Maintenant = new(2026, 12, 4, 14, 0, 0, TimeSpan.Zero);
    private static readonly FormuleAbonnement Premium = new(FormulePremiumId, "Premium", 30, 10m);

    private FakeAbonnementPersonnelRepository _repo = null!;
    private FakePasserelle _passerelle = null!;
    private AbonnementPersonnelService _service = null!;
    private VerificationAccesPremiumService _verification = null!;

    [TestInitialize]
    public void Initialize()
    {
        _repo = new FakeAbonnementPersonnelRepository();
        _repo.Comptes[Particulier] = new CompteAbonnement(UtilisateurId, AgenceId: null, EstGestionnaireAgence: false);
        _repo.Comptes[AgentAgence] = new CompteAbonnement(99, AgenceId: 5, EstGestionnaireAgence: false);
        _repo.Formules =
        [
            new FormuleAbonnement(1, "Découverte (démo)", 30, 0m),
            Premium,
        ];
        _passerelle = new FakePasserelle();
        var config = new ConfigurationAnnonces();
        var clock = new FixedTimeProvider(Maintenant);
        _service = new AbonnementPersonnelService(
            _repo,
            _passerelle,
            config,
            clock,
            NullLogger<AbonnementPersonnelService>.Instance);
        _verification = new VerificationAccesPremiumService(_repo, config, clock);
    }

    [TestMethod]
    public async Task CheckoutShouldNotGrantRightsUntilPaymentIsConfirmed()
    {
        _passerelle.EnAttente = true;
        await Assert.ThrowsExactlyAsync<PaiementEnAttenteException>(
            () => _service.SouscrireAsync(Particulier, FormulePremiumId, SimulationPaiement.Acceptation, CancellationToken.None));
        Assert.IsNull(_repo.SouscriptionCreee);
        Assert.AreEqual(new CheckoutAbonnement(Particulier, false, UtilisateurId, Premium, null, null),
            _passerelle.Demande?.Checkout);

        var fin = new DateOnly(2027, 1, 15);
        _repo.SouscriptionARenouveler = new SouscriptionARenouveler(7, Premium, fin);
        await Assert.ThrowsExactlyAsync<PaiementEnAttenteException>(
            () => _service.RenouvelerAsync(Particulier, SimulationPaiement.Acceptation, CancellationToken.None));
        Assert.IsNull(_repo.Prolongation);
        Assert.AreEqual(new CheckoutAbonnement(Particulier, false, UtilisateurId, Premium, 7, fin),
            _passerelle.Demande?.Checkout);
    }

    [TestMethod]
    public async Task FreeParticularShouldHaveLimitOfTwoLockedAiAndFree360()
    {
        _repo.AnnoncesPubliees = 2;

        var abonnement = await _service.GetAbonnementAsync(Particulier, CancellationToken.None);

        Assert.IsNull(abonnement.Souscription);
        Assert.AreEqual(2, abonnement.LimiteAnnonces);
        Assert.AreEqual(2, abonnement.AnnoncesPubliees);
        Assert.IsFalse(abonnement.Fonctionnalites.AnnoncesIllimitees);
        Assert.IsFalse(abonnement.Fonctionnalites.RetouchePhotoIa);
        Assert.IsTrue(abonnement.Fonctionnalites.Visites360);
    }

    [TestMethod]
    public async Task GetFormulesShouldReturnPlusAndPremium()
    {
        _repo.Formules = [.. _repo.Formules, new FormuleAbonnement(11, "Plus", 30, 9.99m)];
        var formules = await _service.GetFormulesAsync(Particulier, CancellationToken.None);

        Assert.AreEqual(2, formules.Count);
        Assert.AreEqual("Plus", formules[0].Nom);
        Assert.AreEqual(9.99m, formules[0].Prix);
        Assert.AreEqual(10, formules[0].LimiteAnnonces);
        Assert.IsFalse(formules[0].EstActuelle);
        Assert.IsFalse(formules[0].FonctionnalitesEffectives.RetouchePhotoIa);
        Assert.AreEqual("Premium", formules[1].Nom);
        Assert.AreEqual(10m, formules[1].Prix);
        Assert.AreEqual(30, formules[1].DureeJours);
        Assert.IsNull(formules[1].LimiteAnnonces);
        Assert.IsTrue(formules[1].FonctionnalitesEffectives.RetouchePhotoIa);
        Assert.IsTrue(formules[1].FonctionnalitesEffectives.Visites360);
    }

    [TestMethod]
    public async Task SubscribeShouldPayTenEurosAndActivatePremiumForOneMonth()
    {
        _repo.SouscriptionActiveApresCreation = new SouscriptionAgence(
            "Premium", 30, Aujourdhui, new DateOnly(2027, 1, 4), StatutSouscriptionAgence.Actif, FormulePremiumId);

        var abonnement = await _service.SouscrireAsync(
            Particulier,
            FormulePremiumId,
            SimulationPaiement.Acceptation,
            CancellationToken.None);

        Assert.AreEqual(10m, _passerelle.Demande?.Montant);
        Assert.AreEqual(
            new NouvelleSouscriptionPersonnelle(UtilisateurId, FormulePremiumId, Aujourdhui, new DateOnly(2027, 1, 4)),
            _repo.SouscriptionCreee);
        Assert.IsNull(abonnement.LimiteAnnonces);
        Assert.IsTrue(abonnement.Fonctionnalites.RetouchePhotoIa);
    }

    [TestMethod]
    public async Task RenewShouldExtendParticularSubscriptionByOneMonth()
    {
        _repo.SouscriptionARenouveler = new SouscriptionARenouveler(8, Premium, new DateOnly(2027, 1, 15));
        _repo.SouscriptionActive = new SouscriptionAgence(
            "Premium", 30, Aujourdhui, new DateOnly(2027, 2, 15), StatutSouscriptionAgence.Actif, FormulePremiumId);

        await _service.RenouvelerAsync(Particulier, SimulationPaiement.Acceptation, CancellationToken.None);

        Assert.AreEqual(10m, _passerelle.Demande?.Montant);
        Assert.AreEqual((8, new DateOnly(2027, 1, 15), new DateOnly(2027, 2, 15)), _repo.Prolongation);
    }

    [TestMethod]
    public async Task CancelShouldRevertParticularToFreeLimitOfTwo()
    {
        _repo.ResultatResiliation = ResultatResiliationSouscription.Resiliee;
        _repo.SouscriptionResiliee = new SouscriptionAgence(
            "Premium", 30, Aujourdhui, new DateOnly(2027, 1, 4), StatutSouscriptionAgence.Resilie, FormulePremiumId);

        var abonnement = await _service.ResilierAsync(Particulier, CancellationToken.None);

        Assert.AreEqual(2, abonnement.LimiteAnnonces);
        Assert.IsFalse(abonnement.Fonctionnalites.RetouchePhotoIa);
        Assert.IsTrue(abonnement.Fonctionnalites.Visites360);
    }

    [TestMethod]
    public async Task AgencyMemberShouldBeRefusedOnPersonalSubscriptionService()
    {
        await Assert.ThrowsExactlyAsync<AbonnementPersonnelReserveAuxParticuliersException>(
            () => _service.GetAbonnementAsync(AgentAgence, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<AbonnementPersonnelReserveAuxParticuliersException>(
            () => _service.SouscrireAsync(AgentAgence, FormulePremiumId, SimulationPaiement.Acceptation, CancellationToken.None));
    }

    [TestMethod]
    public async Task VerificationAccesPremiumShouldDenyAiForFreeAndAllowForPremiumAccount()
    {
        Assert.IsFalse(await _verification.PeutModifierLesImagesParIaAsync(Particulier, CancellationToken.None));
        var statutGratuit = await _verification.GetStatutCompteAsync(Particulier, CancellationToken.None);
        Assert.IsFalse(statutGratuit.EstPremium);
        Assert.IsFalse(statutGratuit.Fonctionnalites.RetouchePhotoIa);
        Assert.IsTrue(statutGratuit.Fonctionnalites.Visites360);

        _repo.SouscriptionActiveCompte = new SouscriptionAgence("Premium", 30, Aujourdhui, new DateOnly(2027, 1, 4));

        Assert.IsTrue(await _verification.PeutModifierLesImagesParIaAsync(Particulier, CancellationToken.None));
        Assert.IsTrue(await _verification.PeutModifierLesImagesParIaAsync(AgentAgence, CancellationToken.None));
    }

    private sealed class FakePasserelle : IPasserelleDePaiement
    {
        public bool SimulationDeRefusDisponible => true;
        public bool EnAttente { get; set; }
        public DemandePaiement? Demande { get; private set; }

        public Task<ResultatPaiement> DemanderPaiementAsync(DemandePaiement demande, CancellationToken cancellationToken)
        {
            Demande = demande;
            if (EnAttente) throw new PaiementEnAttenteException(new Uri("https://checkout.stripe.com/"));
            return Task.FromResult(ResultatPaiement.Confirme);
        }
    }

    private sealed class FakeAbonnementPersonnelRepository : IAbonnementPersonnelRepository
    {
        public Dictionary<string, CompteAbonnement> Comptes { get; } = [];
        public IReadOnlyList<FormuleAbonnement> Formules { get; set; } = [];
        public SouscriptionAgence? SouscriptionActive { get; set; }
        public SouscriptionAgence? SouscriptionActiveApresCreation { get; set; }
        public SouscriptionAgence? SouscriptionActiveCompte { get; set; }
        public SouscriptionAgence? SouscriptionResiliee { get; set; }
        public SouscriptionARenouveler? SouscriptionARenouveler { get; set; }
        public ResultatResiliationSouscription ResultatResiliation { get; set; } = ResultatResiliationSouscription.AucuneSouscriptionActive;
        public int AnnoncesPubliees { get; set; }
        public NouvelleSouscriptionPersonnelle? SouscriptionCreee { get; private set; }
        public (int, DateOnly, DateOnly)? Prolongation { get; private set; }

        public Task<CompteAbonnement?> FindCompteAsync(string identityUserId, CancellationToken cancellationToken) =>
            Task.FromResult(Comptes.GetValueOrDefault(identityUserId));

        public Task<SouscriptionAgence?> FindSouscriptionActivePourCompteAsync(CompteAbonnement compte, DateOnly date, CancellationToken cancellationToken) =>
            Task.FromResult(SouscriptionActiveCompte);

        public Task<SouscriptionAgence?> FindSouscriptionActiveUtilisateurAsync(int utilisateurId, DateOnly date, CancellationToken cancellationToken) =>
            Task.FromResult(SouscriptionActive);

        public Task<SouscriptionAgence?> FindSouscriptionResilieeUtilisateurAsync(int utilisateurId, DateOnly date, CancellationToken cancellationToken) =>
            Task.FromResult(SouscriptionResiliee);

        public Task<int> CountAnnoncesPublieesActivesUtilisateurAsync(int utilisateurId, CancellationToken cancellationToken) =>
            Task.FromResult(AnnoncesPubliees);

        public Task<IReadOnlyList<FormuleAbonnement>> GetFormulesAsync(CancellationToken cancellationToken) =>
            Task.FromResult(Formules);

        public Task<FormuleAbonnement?> FindFormuleAsync(int formuleId, CancellationToken cancellationToken) =>
            Task.FromResult(Formules.FirstOrDefault(f => f.Id == formuleId));

        public Task<bool> CreerSouscriptionSiAucuneActiveAsync(NouvelleSouscriptionPersonnelle souscription, CancellationToken cancellationToken)
        {
            SouscriptionCreee = souscription;
            SouscriptionActive = SouscriptionActiveApresCreation;
            return Task.FromResult(true);
        }

        public Task<ResultatResiliationSouscription> ResilierSouscriptionActiveAsync(int utilisateurId, DateOnly date, CancellationToken cancellationToken)
        {
            SouscriptionActive = null;
            return Task.FromResult(ResultatResiliation);
        }

        public Task<SouscriptionARenouveler?> FindSouscriptionARenouvelerAsync(int utilisateurId, DateOnly date, CancellationToken cancellationToken) =>
            Task.FromResult(SouscriptionARenouveler);

        public Task<bool> ProlongerSouscriptionAsync(int souscriptionId, DateOnly dateFinLue, DateOnly nouvelleDateFin, CancellationToken cancellationToken)
        {
            Prolongation = (souscriptionId, dateFinLue, nouvelleDateFin);
            return Task.FromResult(true);
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset maintenant) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => maintenant;
    }
}
