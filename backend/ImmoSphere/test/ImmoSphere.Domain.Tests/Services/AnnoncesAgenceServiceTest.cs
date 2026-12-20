using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public sealed class AnnoncesAgenceServiceTest
{
    private const string Gestionnaire = "identity-gestionnaire";
    private const string AgentSimple = "identity-agent";
    private const string Client = "identity-client";
    private const string GestionnaireSansAgence = "identity-sans-agence";
    private const string AgentSansAgence = "identity-agent-sans-agence";
    private const int AgenceId = 1;
    private const int AgentDeLAgence = 11;
    private const int AgentAutreAgence = 20;

    private static readonly FiltresAnnoncesAgence SansFiltre = new();

    private FakeGestionAgenceRepository _gestion = null!;
    private FakeAnnoncesAgenceRepository _annonces = null!;
    private AnnoncesAgenceService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _gestion = new FakeGestionAgenceRepository();
        _gestion.Gestionnaires[Gestionnaire] = new GestionnaireAgence(true, AgenceId, true, 10);
        _gestion.Gestionnaires[AgentSimple] = new GestionnaireAgence(false, AgenceId, true, AgentDeLAgence);
        _gestion.Gestionnaires[Client] = new GestionnaireAgence(false, AgenceId, false, 13);
        _gestion.Gestionnaires[GestionnaireSansAgence] = new GestionnaireAgence(true, null, true, 14);
        _gestion.Gestionnaires[AgentSansAgence] = new GestionnaireAgence(false, null, true, 15);
        _annonces = new FakeAnnoncesAgenceRepository();
        _annonces.AgentsParAgence[(AgenceId, AgentDeLAgence)] = true;
        var maintenant = new DateTimeOffset(2026, 11, 20, 10, 0, 0, TimeSpan.Zero);
        _service = new AnnoncesAgenceService(_gestion, _annonces, new FixedTimeProvider(maintenant));
    }

    [TestMethod]
    public async Task ListShouldReadTheManagersOwnAgencyWithDefaultCriteria()
    {
        await _service.ListAnnoncesAsync(Gestionnaire, SansFiltre, CancellationToken.None);

        Assert.AreEqual(new ContexteAnnoncesAgence(AgenceId, Gestionnaire, new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc)), _annonces.Contexte);
        Assert.AreEqual(
            new RechercheAnnoncesAgence(null, null, null, null, null, TriAnnoncesAgence.PlusRecentes, 1, ReferentielAnnoncesAgence.TaillePageParDefaut),
            _annonces.Recherche);
    }

    [TestMethod]
    public async Task ListShouldReadEveryFilterAndTrimTheSearch()
    {
        var filtres = new FiltresAnnoncesAgence("  liège ", AgentDeLAgence, "BROUILLON", 2, 3, "PRIX_DECROISSANT", 4, 20);

        await _service.ListAnnoncesAsync(Gestionnaire, filtres, CancellationToken.None);

        Assert.AreEqual(
            new RechercheAnnoncesAgence("liège", AgentDeLAgence, StatutFiltreAnnonce.Brouillon, 2, 3, TriAnnoncesAgence.PrixDecroissant, 4, 20),
            _annonces.Recherche);
    }

    [TestMethod]
    [DataRow(0, 0, 1, 1)]
    [DataRow(-3, 500, 1, ReferentielAnnoncesAgence.TaillePageMax)]
    [DataRow(2, ReferentielAnnoncesAgence.TaillePageMax, 2, ReferentielAnnoncesAgence.TaillePageMax)]
    public async Task PaginationShouldBeBounded(int page, int taille, int pageAttendue, int tailleAttendue)
    {
        await _service.ListAnnoncesAsync(Gestionnaire, new FiltresAnnoncesAgence(Page: page, TaillePage: taille), CancellationToken.None);

        Assert.AreEqual((pageAttendue, tailleAttendue), (_annonces.Recherche!.Page, _annonces.Recherche.TaillePage));
    }

    [TestMethod]
    public async Task AgentOfAnotherAgencyShouldBeRefusedWithoutListing()
    {
        var erreur = await Assert.ThrowsExactlyAsync<ProfilAgenceInvalideException>(
            () => _service.ListAnnoncesAsync(Gestionnaire, new FiltresAnnoncesAgence(AgentId: AgentAutreAgence), CancellationToken.None));

        Assert.AreEqual(RegleProfilAgence.ValeurInconnue, erreur.Regle);
        Assert.AreEqual((AgenceId, AgentAutreAgence), _annonces.AgentVerifie);
        Assert.IsNull(_annonces.Recherche);
    }

    [TestMethod]
    [DataRow("SUPPRIMEE", null)]
    [DataRow(null, "ALPHABETIQUE")]
    public async Task UnknownStatusOrSortShouldBeRefused(string? statut, string? tri)
    {
        var erreur = await Assert.ThrowsExactlyAsync<ProfilAgenceInvalideException>(
            () => _service.ListAnnoncesAsync(Gestionnaire, new FiltresAnnoncesAgence(Statut: statut, Tri: tri), CancellationToken.None));

        Assert.AreEqual(RegleProfilAgence.ValeurInconnue, erreur.Regle);
    }

    [TestMethod]
    public async Task NonPositiveIdentifierShouldBeRefused()
    {
        await Assert.ThrowsExactlyAsync<ProfilAgenceInvalideException>(
            () => _service.ListAnnoncesAsync(Gestionnaire, new FiltresAnnoncesAgence(TypeBienId: 0), CancellationToken.None));
    }

    [TestMethod]
    public async Task TooLongSearchShouldBeRefused()
    {
        string recherche = new('a', ReferentielAnnoncesAgence.LongueurMaxRecherche + 1);

        var erreur = await Assert.ThrowsExactlyAsync<ProfilAgenceInvalideException>(
            () => _service.ListAnnoncesAsync(Gestionnaire, new FiltresAnnoncesAgence(recherche), CancellationToken.None));

        Assert.AreEqual(RegleProfilAgence.TexteTropLong, erreur.Regle);
    }

    [TestMethod]
    public async Task SimpleAgentShouldOnlyReadOwnListingsAndIgnoreOtherAgentFilter()
    {
        await _service.ListAnnoncesAsync(AgentSimple, new FiltresAnnoncesAgence(AgentId: AgentAutreAgence), CancellationToken.None);

        Assert.AreEqual(
            new ContexteAnnoncesAgence(AgenceId, AgentSimple, new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc), AgentDeLAgence),
            _annonces.Contexte);
        Assert.IsNull(_annonces.Recherche!.AgentId);
        Assert.IsNull(_annonces.AgentVerifie);
    }

    [TestMethod]
    public async Task NonAgentShouldBeRefusedBeforeAnyRead()
    {
        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.ListAnnoncesAsync(Client, SansFiltre, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.ListAnnoncesAsync("identity-inconnu", SansFiltre, CancellationToken.None));
        Assert.IsNull(_annonces.Contexte);
    }

    [TestMethod]
    public async Task AgentWithoutAgencyShouldGetNotFound()
    {
        await Assert.ThrowsExactlyAsync<AgenceNonRattacheeException>(
            () => _service.ListAnnoncesAsync(GestionnaireSansAgence, SansFiltre, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<AgenceNonRattacheeException>(
            () => _service.ListAnnoncesAsync(AgentSansAgence, SansFiltre, CancellationToken.None));
    }

    [TestMethod]
    public async Task ReattribuerAgentShouldRequireManagerAndValidIds()
    {
        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.ReattribuerAgentAsync(AgentSimple, 100, AgentDeLAgence, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ProfilAgenceInvalideException>(
            () => _service.ReattribuerAgentAsync(Gestionnaire, 0, AgentDeLAgence, CancellationToken.None));

        var statut = await _service.ReattribuerAgentAsync(Gestionnaire, 100, AgentDeLAgence, CancellationToken.None);
        Assert.AreEqual(StatutReattributionAnnonceAgence.Reattribuee, statut);
        Assert.AreEqual((AgenceId, 100, AgentDeLAgence), _annonces.Reattribution);
    }

    [TestMethod]
    public async Task AnnulerVenteShouldRequireManagerAndValidId()
    {
        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.AnnulerVenteAsync(AgentSimple, 100, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<ProfilAgenceInvalideException>(
            () => _service.AnnulerVenteAsync(Gestionnaire, 0, CancellationToken.None));

        var statut = await _service.AnnulerVenteAsync(Gestionnaire, 100, CancellationToken.None);
        Assert.AreEqual(StatutAnnulationVenteAgence.Annulee, statut);
        Assert.AreEqual((AgenceId, 100, 10), _annonces.AnnulationVente);
    }

    private sealed class FixedTimeProvider(DateTimeOffset maintenant) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => maintenant;
    }

    private sealed class FakeAnnoncesAgenceRepository : IAnnoncesAgenceRepository
    {
        public Dictionary<(int AgenceId, int AgentId), bool> AgentsParAgence { get; } = [];
        public (int AgenceId, int AgentId)? AgentVerifie { get; private set; }
        public ContexteAnnoncesAgence? Contexte { get; private set; }
        public RechercheAnnoncesAgence? Recherche { get; private set; }
        public (int AgenceId, int BienId, int AgentId)? Reattribution { get; private set; }
        public (int AgenceId, int BienId, int? AuteurId)? AnnulationVente { get; private set; }

        public Task<bool> IsAgentOfAgenceAsync(int agenceId, int agentId, CancellationToken cancellationToken)
        {
            AgentVerifie = (agenceId, agentId);
            return Task.FromResult(AgentsParAgence.GetValueOrDefault((agenceId, agentId)));
        }

        public Task<PageAnnoncesAgence> ListAnnoncesAsync(
            ContexteAnnoncesAgence contexte, RechercheAnnoncesAgence recherche, CancellationToken cancellationToken)
        {
            (Contexte, Recherche) = (contexte, recherche);
            return Task.FromResult(new PageAnnoncesAgence(
                [], 0, recherche.Page, recherche.TaillePage, CompteursAnnoncesAgence.Aucun, IndicateursAnnoncesAgence.Aucun));
        }

        public Task<StatutReattributionAnnonceAgence> ReattribuerAgentAsync(
            int agenceId, int bienId, int nouvelAgentId, CancellationToken cancellationToken)
        {
            Reattribution = (agenceId, bienId, nouvelAgentId);
            return Task.FromResult(StatutReattributionAnnonceAgence.Reattribuee);
        }

        public Task<StatutAnnulationVenteAgence> AnnulerVenteAsync(
            int agenceId, int bienId, int? auteurId, DateTime maintenantUtc, CancellationToken cancellationToken)
        {
            AnnulationVente = (agenceId, bienId, auteurId);
            return Task.FromResult(StatutAnnulationVenteAgence.Annulee);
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
