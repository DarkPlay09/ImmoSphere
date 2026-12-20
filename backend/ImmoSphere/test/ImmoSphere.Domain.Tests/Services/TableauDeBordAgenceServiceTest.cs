using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public sealed class TableauDeBordAgenceServiceTest
{
    private const string Gestionnaire = "identity-gestionnaire";
    private const string AutreGestionnaire = "identity-autre-gestionnaire";

    private StubAnnoncesAgenceService _annonces = null!;
    private StubRendezVousAgenceService _rendezVous = null!;
    private TableauDeBordAgenceService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _annonces = new StubAnnoncesAgenceService();
        _rendezVous = new StubRendezVousAgenceService();
        _service = new TableauDeBordAgenceService(_annonces, _rendezVous);
    }

    [TestMethod]
    public async Task DashboardShouldAskTheFourMostRecentListingsAndTheTwoNextPendingRequests()
    {
        await _service.GetTableauDeBordAsync(Gestionnaire, CancellationToken.None);

        Assert.AreEqual(new FiltresAnnoncesAgence(Tri: "RECENTES", Page: 1, TaillePage: 4), _annonces.ReceivedFiltres);
        Assert.AreEqual(new FiltresRendezVousAgence(Statut: "A_TRAITER", Page: 1, TaillePage: 2), _rendezVous.ReceivedFiltres);
        CollectionAssert.AreEqual(new[] { Gestionnaire, Gestionnaire }, _rendezVous.ReceivedUserIds);
        Assert.AreEqual(Gestionnaire, _annonces.ReceivedUserId);
    }

    [TestMethod]
    public async Task DashboardShouldReuseTheCountersOfTheListingsAndAppointmentsPages()
    {
        _annonces.Page = PageAnnonces([Annonce(7), Annonce(6)], new IndicateursAnnoncesAgence(32, 3, 4, 1));
        _rendezVous.Page = PageRendezVous([RendezVous(84)], new CompteursRendezVousAgence(3, 9, 12, 1, 2, 4));
        _rendezVous.Modifications = 2;

        var tableau = await _service.GetTableauDeBordAsync(Gestionnaire, CancellationToken.None);

        Assert.AreEqual(new CompteursTableauDeBordAgence(32, 4, 3, 2), tableau.Compteurs);
        CollectionAssert.AreEqual(new[] { 84 }, tableau.DemandesATraiter.Select(r => r.Id).ToArray());
        CollectionAssert.AreEqual(new[] { 7, 6 }, tableau.DernieresAnnonces.Select(a => a.Id).ToArray());
    }

    [TestMethod]
    public async Task AgencyWithoutDataShouldGetZeroCountersAndEmptyLists()
    {
        var tableau = await _service.GetTableauDeBordAsync(Gestionnaire, CancellationToken.None);

        Assert.AreEqual(new CompteursTableauDeBordAgence(0, 0, 0, 0), tableau.Compteurs);
        Assert.AreEqual(0, tableau.DemandesATraiter.Count);
        Assert.AreEqual(0, tableau.DernieresAnnonces.Count);
    }

    [TestMethod]
    public async Task NonManagerShouldBeRefusedBeforeAnyAppointmentIsRead()
    {
        _annonces.Erreur = new AgenceManagerRequiredException();

        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.GetTableauDeBordAsync(Gestionnaire, CancellationToken.None));
        Assert.AreEqual(0, _rendezVous.ReceivedUserIds.Count);
    }

    [TestMethod]
    public async Task ManagerWithoutAgencyShouldGetNotFound()
    {
        _annonces.Erreur = new AgenceNonRattacheeException();

        await Assert.ThrowsExactlyAsync<AgenceNonRattacheeException>(
            () => _service.GetTableauDeBordAsync(Gestionnaire, CancellationToken.None));
    }

    [TestMethod]
    public async Task EachManagerShouldOnlyQueryWithTheirOwnSession()
    {
        // L'agence n'est jamais un paramètre : seul l'utilisateur connecté est transmis aux services d'accès.
        await _service.GetTableauDeBordAsync(AutreGestionnaire, CancellationToken.None);

        Assert.AreEqual(AutreGestionnaire, _annonces.ReceivedUserId);
        CollectionAssert.AreEqual(new[] { AutreGestionnaire, AutreGestionnaire }, _rendezVous.ReceivedUserIds);
    }

    private static PageAnnoncesAgence PageAnnonces(IReadOnlyList<AnnonceAgence> annonces, IndicateursAnnoncesAgence indicateurs) =>
        new(annonces, annonces.Count, 1, 4, CompteursAnnoncesAgence.Aucun, indicateurs);

    private static PageRendezVousAgence PageRendezVous(IReadOnlyList<RendezVousAgence> rendezVous, CompteursRendezVousAgence compteurs) =>
        new(rendezVous, rendezVous.Count, 1, 2, compteurs, []);

    private static AnnonceAgence Annonce(int id) => new(
        id,
        $"Annonce {id}",
        null,
        new AdresseAnnonceAgence(null, "4000", "Liège"),
        new PrixAnnonceAgence(285_000m, 94m, "Vente"),
        StatutAnnonce.Publiee,
        null,
        false,
        null,
        new AgentResponsableAnnonce(11, "Claire", "Renard", null),
        false);

    private static RendezVousAgence RendezVous(int id) => new(
        id,
        new DateTime(2026, 10, 16, 12, 30, 0, DateTimeKind.Utc),
        30,
        StatutsRendezVous.Propose,
        false,
        true,
        new BienRendezVousAgence(100, "Appartement", null, null, null, "4000", "Liège", null, null, null, "Vente"),
        new ClientRendezVousAgence("Loick", "Carlier", null, null),
        new AgentRendezVousAgence(11, "Claire", "Renard", null));

    private sealed class StubAnnoncesAgenceService : IAnnoncesAgenceService
    {
        public Exception? Erreur { get; set; }
        public PageAnnoncesAgence Page { get; set; } = PageAnnonces([], IndicateursAnnoncesAgence.Aucun);
        public string? ReceivedUserId { get; private set; }
        public FiltresAnnoncesAgence? ReceivedFiltres { get; private set; }

        public Task<PageAnnoncesAgence> ListAnnoncesAsync(
            string identityUserId, FiltresAnnoncesAgence filtres, CancellationToken cancellationToken)
        {
            (ReceivedUserId, ReceivedFiltres) = (identityUserId, filtres);
            return Erreur is null ? Task.FromResult(Page) : Task.FromException<PageAnnoncesAgence>(Erreur);
        }

        public Task<StatutReattributionAnnonceAgence> ReattribuerAgentAsync(
            string identityUserId, int bienId, int nouvelAgentId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<StatutAnnulationVenteAgence> AnnulerVenteAsync(
            string identityUserId, int bienId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class StubRendezVousAgenceService : IRendezVousAgenceService
    {
        public PageRendezVousAgence Page { get; set; } = PageRendezVous([], CompteursRendezVousAgence.Aucun);
        public int Modifications { get; set; }
        public List<string> ReceivedUserIds { get; } = [];
        public FiltresRendezVousAgence? ReceivedFiltres { get; private set; }

        public Task<PageRendezVousAgence> ListRendezVousAsync(
            string identityUserId, FiltresRendezVousAgence filtres, CancellationToken cancellationToken)
        {
            ReceivedUserIds.Add(identityUserId);
            ReceivedFiltres = filtres;
            return Task.FromResult(Page);
        }

        public Task<int> CompterModificationsEnAttenteAsync(string identityUserId, CancellationToken cancellationToken)
        {
            ReceivedUserIds.Add(identityUserId);
            return Task.FromResult(Modifications);
        }
    }
}
