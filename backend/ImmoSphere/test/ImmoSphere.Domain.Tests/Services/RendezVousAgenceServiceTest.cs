using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public sealed class RendezVousAgenceServiceTest
{
    private const string Gestionnaire = "identity-gestionnaire";
    private const string AgentSimple = "identity-agent";
    private const string Client = "identity-client";
    private const string GestionnaireSansAgence = "identity-sans-agence";
    private const string AgentSansAgence = "identity-agent-sans-agence";
    private const int AgenceId = 1;
    private const int AgentDeLAgence = 11;
    private const int AgentAutreAgence = 20;
    private const int BienDeLAgence = 100;
    private const int BienAutreAgence = 200;

    private static readonly FiltresRendezVousAgence SansFiltre = new();

    private FakeGestionAgenceRepository _gestion = null!;
    private FakeRendezVousAgenceRepository _rendezVous = null!;
    private RendezVousAgenceService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _gestion = new FakeGestionAgenceRepository();
        _gestion.Gestionnaires[Gestionnaire] = new GestionnaireAgence(true, AgenceId, true, 10);
        _gestion.Gestionnaires[AgentSimple] = new GestionnaireAgence(false, AgenceId, true, AgentDeLAgence);
        _gestion.Gestionnaires[Client] = new GestionnaireAgence(false, AgenceId, false, 13);
        _gestion.Gestionnaires[GestionnaireSansAgence] = new GestionnaireAgence(true, null, true, 14);
        _gestion.Gestionnaires[AgentSansAgence] = new GestionnaireAgence(false, null, true, 15);

        _rendezVous = new FakeRendezVousAgenceRepository();
        _rendezVous.AgentsParAgence[(AgenceId, AgentDeLAgence)] = true;
        _rendezVous.BiensParAgence[(AgenceId, BienDeLAgence)] = true;

        // Mercredi 14 octobre 2026 à 10h00 UTC (lundi de la semaine : 12 octobre 2026).
        var maintenant = new DateTimeOffset(2026, 10, 14, 10, 0, 0, TimeSpan.Zero);
        _service = new RendezVousAgenceService(_gestion, _rendezVous, new FixedTimeProvider(maintenant));
    }

    [TestMethod]
    public async Task ListShouldReadTheManagersOwnAgencyWithDefaultCriteria()
    {
        await _service.ListRendezVousAsync(Gestionnaire, SansFiltre, CancellationToken.None);

        Assert.AreEqual(AgenceId, _rendezVous.Contexte!.AgenceId);
        Assert.AreEqual(Gestionnaire, _rendezVous.Contexte.IdentityUserId);
        Assert.AreEqual(new DateTime(2026, 10, 19, 0, 0, 0, DateTimeKind.Utc), _rendezVous.Contexte.Bornes.FinSemaineUtc);
        Assert.AreEqual(
            new RechercheRendezVousAgence(null, null, null, null, null, 1, ReferentielRendezVousAgence.TaillePageParDefaut),
            _rendezVous.Recherche);
    }

    [TestMethod]
    public async Task ListShouldValidateFiltersAndComputeMonthBounds()
    {
        var filtres = new FiltresRendezVousAgence("  carlier ", AgentDeLAgence, BienDeLAgence, "A_TRAITER", "CE_MOIS", 2, 15);

        await _service.ListRendezVousAsync(Gestionnaire, filtres, CancellationToken.None);

        Assert.AreEqual(
            new RechercheRendezVousAgence("carlier", AgentDeLAgence, BienDeLAgence, StatutFiltreRendezVous.ATraiter, PeriodeRendezVousAgence.CeMois, 2, 15),
            _rendezVous.Recherche);
        Assert.AreEqual(new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc), _rendezVous.Contexte!.Bornes.DebutPeriodeUtc);
        Assert.AreEqual(new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc), _rendezVous.Contexte.Bornes.FinPeriodeUtc);
    }

    [TestMethod]
    public async Task AgentOfAnotherAgencyShouldBeRefusedWithoutListing()
    {
        var erreur = await Assert.ThrowsExactlyAsync<ProfilAgenceInvalideException>(
            () => _service.ListRendezVousAsync(Gestionnaire, new FiltresRendezVousAgence(AgentId: AgentAutreAgence), CancellationToken.None));

        Assert.AreEqual(RegleProfilAgence.ValeurInconnue, erreur.Regle);
        Assert.AreEqual((AgenceId, AgentAutreAgence), _rendezVous.AgentVerifie);
        Assert.IsNull(_rendezVous.Recherche);
    }

    [TestMethod]
    public async Task PropertyOfAnotherAgencyShouldBeRefusedWithoutListing()
    {
        var erreur = await Assert.ThrowsExactlyAsync<ProfilAgenceInvalideException>(
            () => _service.ListRendezVousAsync(Gestionnaire, new FiltresRendezVousAgence(BienId: BienAutreAgence), CancellationToken.None));

        Assert.AreEqual(RegleProfilAgence.ValeurInconnue, erreur.Regle);
        Assert.IsNull(_rendezVous.Recherche);
    }

    [TestMethod]
    [DataRow("INCONNU", null)]
    [DataRow(null, "CETTE_ANNEE")]
    public async Task UnknownStatusOrPeriodShouldBeRefused(string? statut, string? periode)
    {
        var erreur = await Assert.ThrowsExactlyAsync<ProfilAgenceInvalideException>(
            () => _service.ListRendezVousAsync(Gestionnaire, new FiltresRendezVousAgence(Statut: statut, Periode: periode), CancellationToken.None));

        Assert.AreEqual(RegleProfilAgence.ValeurInconnue, erreur.Regle);
    }

    [TestMethod]
    public async Task SimpleAgentShouldOnlyReadOwnAppointmentsAndIgnoreOtherAgentFilter()
    {
        await _service.ListRendezVousAsync(AgentSimple, new FiltresRendezVousAgence(AgentId: AgentAutreAgence), CancellationToken.None);

        Assert.AreEqual(AgenceId, _rendezVous.Contexte!.AgenceId);
        Assert.AreEqual(AgentDeLAgence, _rendezVous.Contexte.AgentId);
        Assert.IsNull(_rendezVous.Recherche!.AgentId);
        Assert.IsNull(_rendezVous.AgentVerifie);
    }

    [TestMethod]
    public async Task NonAgentShouldBeRefusedBeforeAnyRead()
    {
        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.ListRendezVousAsync(Client, SansFiltre, CancellationToken.None));
        Assert.IsNull(_rendezVous.Contexte);
    }

    [TestMethod]
    public async Task AgentWithoutAgencyShouldGetNotFound()
    {
        await Assert.ThrowsExactlyAsync<AgenceNonRattacheeException>(
            () => _service.ListRendezVousAsync(GestionnaireSansAgence, SansFiltre, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<AgenceNonRattacheeException>(
            () => _service.ListRendezVousAsync(AgentSansAgence, SansFiltre, CancellationToken.None));
    }

    [TestMethod]
    public async Task CountPendingModificationsShouldReadTheManagersAgencyAtServerTime()
    {
        _rendezVous.ModificationsEnAttente = 2;

        int total = await _service.CompterModificationsEnAttenteAsync(Gestionnaire, CancellationToken.None);

        Assert.AreEqual(2, total);
        Assert.AreEqual((AgenceId, new DateTime(2026, 10, 14, 10, 0, 0, DateTimeKind.Utc), (int?)null), _rendezVous.ModificationsDemandees);
    }

    [TestMethod]
    public async Task CountPendingModificationsForSimpleAgentShouldScopeToThatAgent()
    {
        _rendezVous.ModificationsEnAttente = 1;

        int total = await _service.CompterModificationsEnAttenteAsync(AgentSimple, CancellationToken.None);

        Assert.AreEqual(1, total);
        Assert.AreEqual((AgenceId, new DateTime(2026, 10, 14, 10, 0, 0, DateTimeKind.Utc), (int?)AgentDeLAgence), _rendezVous.ModificationsDemandees);
    }

    [TestMethod]
    public async Task CountPendingModificationsShouldRefuseNonAgent()
    {
        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.CompterModificationsEnAttenteAsync(Client, CancellationToken.None));
        Assert.IsNull(_rendezVous.ModificationsDemandees);
    }

    private sealed class FixedTimeProvider(DateTimeOffset maintenant) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => maintenant;
    }

    private sealed class FakeRendezVousAgenceRepository : IRendezVousAgenceRepository
    {
        public Dictionary<(int AgenceId, int AgentId), bool> AgentsParAgence { get; } = [];
        public Dictionary<(int AgenceId, int BienId), bool> BiensParAgence { get; } = [];
        public (int AgenceId, int AgentId)? AgentVerifie { get; private set; }
        public ContexteRendezVousAgence? Contexte { get; private set; }
        public RechercheRendezVousAgence? Recherche { get; private set; }
        public int ModificationsEnAttente { get; set; }
        public (int AgenceId, DateTime MaintenantUtc, int? AgentId)? ModificationsDemandees { get; private set; }

        public Task<bool> IsAgentOfAgenceAsync(int agenceId, int agentId, CancellationToken cancellationToken)
        {
            AgentVerifie = (agenceId, agentId);
            return Task.FromResult(AgentsParAgence.GetValueOrDefault((agenceId, agentId)));
        }

        public Task<bool> IsBienOfAgenceAsync(int agenceId, int bienId, CancellationToken cancellationToken) =>
            Task.FromResult(BiensParAgence.GetValueOrDefault((agenceId, bienId)));

        public Task<PageRendezVousAgence> ListRendezVousAsync(
            ContexteRendezVousAgence contexte, RechercheRendezVousAgence recherche, CancellationToken cancellationToken)
        {
            (Contexte, Recherche) = (contexte, recherche);
            return Task.FromResult(new PageRendezVousAgence(
                [], 0, recherche.Page, recherche.TaillePage, CompteursRendezVousAgence.Aucun, []));
        }

        public Task<int> CompterModificationsEnAttenteAsync(
            int agenceId, DateTime maintenantUtc, CancellationToken cancellationToken, int? agentId = null)
        {
            ModificationsDemandees = (agenceId, maintenantUtc, agentId);
            return Task.FromResult(ModificationsEnAttente);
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
}
