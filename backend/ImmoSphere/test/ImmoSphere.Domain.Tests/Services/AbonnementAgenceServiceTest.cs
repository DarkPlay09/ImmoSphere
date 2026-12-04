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
    private const string AgentSimple = "identity-agent";
    private const int AgenceId = 1;
    private const string FormulePremium = "Premium (démo)";
    private static readonly DateTimeOffset Maintenant = new(2026, 12, 4, 23, 30, 0, TimeSpan.Zero);

    private readonly ConfigurationAnnonces _configuration = new()
    {
        LimiteAgenceParDefaut = 20,
        LimitesParAbonnement = new(StringComparer.OrdinalIgnoreCase) { [FormulePremium] = 50, ["Vide"] = 0 },
    };

    private FakeGestionAgenceRepository _gestion = null!;
    private FakeAbonnementAgenceRepository _abonnements = null!;
    private AbonnementAgenceService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _gestion = new FakeGestionAgenceRepository();
        _gestion.Gestionnaires[Gestionnaire] = new GestionnaireAgence(true, AgenceId);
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
    }

    [TestMethod]
    public async Task LimitShouldComeFromThePlanLikeTheCreationQuota()
    {
        _abonnements.Souscription = new SouscriptionAgence(FormulePremium, 30, null, null);

        var abonnement = await _service.GetAbonnementAsync(Gestionnaire, CancellationToken.None);

        Assert.AreEqual(50, abonnement.LimiteAnnonces);
    }

    [TestMethod]
    public async Task AgencyWithoutActiveSubscriptionShouldGetTheDefaultAgencyLimit()
    {
        var abonnement = await _service.GetAbonnementAsync(Gestionnaire, CancellationToken.None);

        Assert.IsNull(abonnement.Souscription);
        Assert.AreEqual(20, abonnement.LimiteAnnonces);
    }

    [TestMethod]
    public void LimitShouldNeverBeLowerThanOneAndUnknownPlanShouldUseTheDefault()
    {
        Assert.AreEqual(1, RegleAbonnementAgence.LimiteAnnonces(_configuration, "Vide"));
        Assert.AreEqual(20, RegleAbonnementAgence.LimiteAnnonces(_configuration, "Formule inconnue"));
        Assert.AreEqual(50, RegleAbonnementAgence.LimiteAnnonces(_configuration, "premium (DÉMO)"));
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

    private sealed class FakeAbonnementAgenceRepository : IAbonnementAgenceRepository
    {
        public SouscriptionAgence? Souscription { get; set; }
        public int? AgenceIdSouscription { get; private set; }
        public int? AgenceIdCapacites { get; private set; }
        public DateOnly? Date { get; private set; }

        public Task<SouscriptionAgence?> FindSouscriptionActiveAsync(int agenceId, DateOnly date, CancellationToken cancellationToken)
        {
            (AgenceIdSouscription, Date) = (agenceId, date);
            return Task.FromResult(Souscription);
        }

        public Task<CapacitesAgence> GetCapacitesAsync(int agenceId, CancellationToken cancellationToken)
        {
            AgenceIdCapacites = agenceId;
            return Task.FromResult(new CapacitesAgence(6, 3));
        }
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
