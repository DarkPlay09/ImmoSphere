using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;

namespace ImmoSphere.Domain.Tests.Services;

/// <summary>Abonnement de l'agence du gestionnaire (UC26, US 26.7).</summary>
[TestClass]
public sealed class AbonnementAgenceServiceTest
{
    private const string Gestionnaire = "identity-gestionnaire";
    private const string AutreGestionnaire = "identity-autre-gestionnaire";
    private const string AgentSimple = "identity-agent";
    private const int AgenceId = 1;
    private const int AutreAgenceId = 2;
    private const string FormuleDecouverte = "Découverte (démo)";
    private const string FormulePremium = "Premium";
    private const string FormulePremiumLegacy = "Premium (démo)";
    private static readonly DateTimeOffset Maintenant = new(2026, 12, 4, 23, 30, 0, TimeSpan.Zero);

    private readonly ConfigurationAnnonces _configuration = new()
    {
        LimiteAgenceParDefaut = RegleAbonnementAgence.LimiteGratuiteParDefaut,
        LimiteParticulier = RegleAbonnementAgence.LimiteGratuiteParDefaut,
        LimitesParAbonnement = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Vide"] = 0,
        },
    };

    private FakeGestionAgenceRepository _gestion = null!;
    private FakeAbonnementAgenceRepository _abonnements = null!;
    private AbonnementAgenceService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _gestion = new FakeGestionAgenceRepository();
        _gestion.Gestionnaires[Gestionnaire] = new GestionnaireAgence(true, AgenceId);
        _gestion.Gestionnaires[AutreGestionnaire] = new GestionnaireAgence(true, AutreAgenceId);
        _gestion.Gestionnaires[AgentSimple] = new GestionnaireAgence(false, AgenceId);
        _abonnements = new FakeAbonnementAgenceRepository();
        _service = new AbonnementAgenceService(_gestion, _abonnements, _configuration, new FixedTimeProvider(Maintenant));
    }

    [TestMethod]
    public async Task GetShouldReadThePlanAndCapacitiesOfTheManagersOwnAgencyAtTodaysDate()
    {
        _abonnements.Souscription = new SouscriptionAgence(FormulePremium, 30, new DateOnly(2026, 11, 4), new DateOnly(2027, 11, 4));

        var abonnement = await _service.GetAbonnementAsync(Gestionnaire, CancellationToken.None);

        Assert.AreEqual((AgenceId, AgenceId), (_abonnements.AgenceIdSouscription, _abonnements.AgenceIdCapacites));
        Assert.AreEqual(new DateOnly(2026, 12, 4), _abonnements.Date);
        Assert.AreSame(_abonnements.Souscription, abonnement.Souscription);
        Assert.AreEqual(new CapacitesAgence(6, 3), abonnement.Capacites);
        Assert.AreEqual(new FonctionnalitesAbonnement(true, true, true), abonnement.Fonctionnalites);
    }

    [TestMethod]
    public async Task PremiumShouldGrantUnlimitedListingsAndAiPhotoEditing()
    {
        _abonnements.Souscription = new SouscriptionAgence(FormulePremium, 30, null, null);

        var abonnement = await _service.GetAbonnementAsync(Gestionnaire, CancellationToken.None);

        Assert.IsNull(abonnement.LimiteAnnonces);
        Assert.AreEqual(2, abonnement.LimiteGratuite);
        Assert.IsTrue(abonnement.FonctionnalitesEffectives.AnnoncesIllimitees);
        Assert.IsTrue(abonnement.FonctionnalitesEffectives.RetouchePhotoIa);
        Assert.IsTrue(abonnement.FonctionnalitesEffectives.Visites360);
    }

    [TestMethod]
    public async Task AgencyWithoutActiveSubscriptionShouldGetTheFreeLimitOfTwoAndFree360()
    {
        var abonnement = await _service.GetAbonnementAsync(Gestionnaire, CancellationToken.None);

        Assert.IsNull(abonnement.Souscription);
        Assert.AreEqual(2, abonnement.LimiteAnnonces);
        Assert.IsFalse(abonnement.FonctionnalitesEffectives.AnnoncesIllimitees);
        Assert.IsFalse(abonnement.FonctionnalitesEffectives.RetouchePhotoIa);
        Assert.IsTrue(abonnement.FonctionnalitesEffectives.Visites360);
    }

    [TestMethod]
    public void LimitShouldEnforceFreeDefaultOfTwoAndUnlimitedForPremiumAndLegacyPremium()
    {
        Assert.AreEqual(1, RegleAbonnementAgence.LimiteAnnonces(_configuration, "Vide"));
        Assert.AreEqual(2, RegleAbonnementAgence.LimiteAnnonces(_configuration, "Formule inconnue"));
        Assert.IsNull(RegleAbonnementAgence.LimiteAnnonces(_configuration, "PREMIUM"));
        Assert.IsNull(RegleAbonnementAgence.LimiteAnnonces(_configuration, "premium (DÉMO)"));
        Assert.IsTrue(RegleAbonnementAgence.PeutModifierLesImagesParIa(FormulePremium));
        Assert.IsTrue(RegleAbonnementAgence.PeutModifierLesImagesParIa(FormulePremiumLegacy));
        Assert.IsFalse(RegleAbonnementAgence.PeutModifierLesImagesParIa(null));
        Assert.IsFalse(RegleAbonnementAgence.PeutModifierLesImagesParIa(FormuleDecouverte));
    }

    [TestMethod]
    public async Task NonManagerShouldBeRefusedBeforeAnyRead()
    {
        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.GetAbonnementAsync(AgentSimple, CancellationToken.None));

        Assert.IsNull(_abonnements.AgenceIdSouscription);
        Assert.IsNull(_abonnements.AgenceIdCapacites);
    }

    [TestMethod]
    public async Task UnknownUserShouldBeRefused()
    {
        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.GetAbonnementAsync("identity-inconnu", CancellationToken.None));
    }

    [TestMethod]
    public async Task GetFormulesShouldExposePlusAndMarkLegacyPremiumAsCurrent()
    {
        _abonnements.Souscription = new SouscriptionAgence(FormulePremiumLegacy, 30, new DateOnly(2026, 11, 4), new DateOnly(2027, 11, 4), StatutSouscriptionAgence.Actif, FormuleId: 2);
        _abonnements.Formules =
        [
            new FormuleAbonnement(1, FormuleDecouverte, 30, 0m),
            new FormuleAbonnement(2, FormulePremiumLegacy, 30, 19.99m),
            new FormuleAbonnement(3, FormulePremium, 30, 19.99m),
            new FormuleAbonnement(4, "Plus", 30, 9.99m),
        ];

        var formules = await _service.GetFormulesAsync(Gestionnaire, CancellationToken.None);

        Assert.AreEqual(2, formules.Count);
        Assert.AreEqual("Plus", formules[0].Nom);
        Assert.AreEqual(9.99m, formules[0].Prix);
        Assert.AreEqual(10, formules[0].LimiteAnnonces);
        Assert.IsFalse(formules[0].EstActuelle);
        Assert.IsFalse(formules[0].FonctionnalitesEffectives.RetouchePhotoIa);
        Assert.AreEqual(3, formules[1].Id);
        Assert.AreEqual(FormulePremium, formules[1].Nom);
        Assert.AreEqual(19.99m, formules[1].Prix);
        Assert.AreEqual(30, formules[1].DureeJours);
        Assert.IsNull(formules[1].LimiteAnnonces);
        Assert.IsTrue(formules[1].EstActuelle);
        Assert.AreEqual(new FonctionnalitesAbonnement(true, true, true), formules[1].Fonctionnalites);
    }

    [TestMethod]
    public async Task CancelShouldCancelManagersOwnAgencyOnlyAndRevertLimitToFreeLimitOfTwo()
    {
        _abonnements.SouscriptionResiliee = new SouscriptionAgence(
            FormulePremium,
            30,
            new DateOnly(2026, 11, 4),
            new DateOnly(2027, 11, 4),
            StatutSouscriptionAgence.Resilie,
            FormuleId: 3);
        _abonnements.ResultatResiliation = ResultatResiliationSouscription.Resiliee;

        var abonnement = await _service.ResilierAbonnementAsync(Gestionnaire, CancellationToken.None);

        Assert.AreEqual(AgenceId, _abonnements.AgenceIdResiliation);
        Assert.AreEqual(new DateOnly(2026, 12, 4), _abonnements.DateResiliation);
        Assert.AreEqual(StatutSouscriptionAgence.Resilie, abonnement.Souscription?.Statut);
        Assert.AreEqual(2, abonnement.LimiteAnnonces);
        Assert.IsFalse(abonnement.FonctionnalitesEffectives.RetouchePhotoIa);
    }

    [TestMethod]
    public async Task CancelShouldUseCallingManagersAgencyAndNeverTouchAnotherAgency()
    {
        _abonnements.ResultatResiliation = ResultatResiliationSouscription.Resiliee;

        await _service.ResilierAbonnementAsync(AutreGestionnaire, CancellationToken.None);

        Assert.AreEqual(AutreAgenceId, _abonnements.AgenceIdResiliation);
        Assert.AreNotEqual(AgenceId, _abonnements.AgenceIdResiliation);
    }

    [TestMethod]
    public async Task CancelWhenAlreadyCancelledShouldThrowConflictException()
    {
        _abonnements.ResultatResiliation = ResultatResiliationSouscription.DejaResiliee;

        await Assert.ThrowsExactlyAsync<AbonnementDejaResilieException>(
            () => _service.ResilierAbonnementAsync(Gestionnaire, CancellationToken.None));
    }

    [TestMethod]
    public async Task CancelWithoutActiveSubscriptionShouldThrowConflictException()
    {
        _abonnements.ResultatResiliation = ResultatResiliationSouscription.AucuneSouscriptionActive;

        await Assert.ThrowsExactlyAsync<AucunAbonnementActifException>(
            () => _service.ResilierAbonnementAsync(Gestionnaire, CancellationToken.None));
    }

    private sealed class FakeAbonnementAgenceRepository : IAbonnementAgenceRepository
    {
        public SouscriptionAgence? Souscription { get; set; }
        public SouscriptionAgence? SouscriptionResiliee { get; set; }
        public IReadOnlyList<FormuleAbonnement> Formules { get; set; } = [];
        public ResultatResiliationSouscription ResultatResiliation { get; set; } = ResultatResiliationSouscription.AucuneSouscriptionActive;
        public int? AgenceIdSouscription { get; private set; }
        public int? AgenceIdCapacites { get; private set; }
        public int? AgenceIdResiliation { get; private set; }
        public DateOnly? Date { get; private set; }
        public DateOnly? DateResiliation { get; private set; }

        public Task<SouscriptionAgence?> FindSouscriptionActiveAsync(int agenceId, DateOnly date, CancellationToken cancellationToken)
        {
            (AgenceIdSouscription, Date) = (agenceId, date);
            return Task.FromResult(Souscription);
        }

        public Task<SouscriptionAgence?> FindSouscriptionResilieeAsync(int agenceId, DateOnly date, CancellationToken cancellationToken) =>
            Task.FromResult(SouscriptionResiliee);

        public Task<CapacitesAgence> GetCapacitesAsync(int agenceId, CancellationToken cancellationToken)
        {
            AgenceIdCapacites = agenceId;
            return Task.FromResult(new CapacitesAgence(6, 3));
        }

        public Task<IReadOnlyList<FormuleAbonnement>> GetFormulesAsync(CancellationToken cancellationToken) =>
            Task.FromResult(Formules);

        public Task<ResultatResiliationSouscription> ResilierSouscriptionActiveAsync(int agenceId, DateOnly date, CancellationToken cancellationToken)
        {
            (AgenceIdResiliation, DateResiliation) = (agenceId, date);
            return Task.FromResult(ResultatResiliation);
        }

        public Task<FormuleAbonnement?> FindFormuleAsync(int formuleId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> CreerSouscriptionSiAucuneActiveAsync(NouvelleSouscription souscription, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<SouscriptionARenouveler?> FindSouscriptionARenouvelerAsync(int agenceId, DateOnly date, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> ProlongerSouscriptionAsync(int souscriptionId, DateOnly dateFinLue, DateOnly nouvelleDateFin, CancellationToken cancellationToken) =>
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
