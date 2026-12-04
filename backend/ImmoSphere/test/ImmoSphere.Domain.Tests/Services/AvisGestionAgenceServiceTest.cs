using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Tests.Services;

/// <summary>Avis clients de l'agence du gestionnaire (UC26, US 26.6).</summary>
[TestClass]
public sealed class AvisGestionAgenceServiceTest
{
    private const string Gestionnaire = "identity-gestionnaire";
    private const string AgentSimple = "identity-agent";
    private const string GestionnaireSansAgence = "identity-sans-agence";
    private const int AgenceId = 1;

    private static readonly ResumeAvis ResumePublic = new()
    {
        NoteMoyenne = 4.2,
        NombreAvis = 4,
        Repartition = [new(5, 2), new(4, 1), new(3, 0), new(2, 1), new(1, 0)],
    };

    private FakeGestionAgenceRepository _gestion = null!;
    private FakeAvisGestionAgenceRepository _avis = null!;
    private StubAvisService _avisPublics = null!;
    private AvisGestionAgenceService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _gestion = new FakeGestionAgenceRepository();
        _gestion.Gestionnaires[Gestionnaire] = new GestionnaireAgence(true, AgenceId);
        _gestion.Gestionnaires[AgentSimple] = new GestionnaireAgence(false, AgenceId);
        _gestion.Gestionnaires[GestionnaireSansAgence] = new GestionnaireAgence(true, null);
        _avis = new FakeAvisGestionAgenceRepository();
        _avisPublics = new StubAvisService();
        _service = new AvisGestionAgenceService(_gestion, _avis, _avisPublics);
    }

    [TestMethod]
    public async Task GetShouldReadTheReviewsOfTheManagersOwnAgency()
    {
        var page = await _service.GetAvisAsync(Gestionnaire, null, 1, 10, CancellationToken.None);

        Assert.AreEqual(AgenceId, _avis.AgenceId);
        Assert.AreEqual(AgenceId, _avisPublics.AgenceId);
        Assert.AreEqual(1, page.Avis.Count);
        Assert.AreEqual(7, page.NombreResultats);
    }

    [TestMethod]
    public async Task SummaryShouldBeExactlyTheOneOfThePublicReviewsPage()
    {
        var page = await _service.GetAvisAsync(Gestionnaire, "meuse", 1, 10, CancellationToken.None);

        // Résumé non filtré par la recherche, calculé par le service partagé (UC9 et UC37).
        Assert.AreSame(ResumePublic, page.Resume);
        Assert.AreEqual(4.2, page.Resume.NoteMoyenne);
    }

    [TestMethod]
    public async Task SearchShouldBeTrimmedAndBlankSearchShouldMeanNoFilter()
    {
        await _service.GetAvisAsync(Gestionnaire, "  Marie ", 1, 10, CancellationToken.None);
        Assert.AreEqual("Marie", _avis.Recherche!.Texte);

        await _service.GetAvisAsync(Gestionnaire, "   ", 1, 10, CancellationToken.None);
        Assert.IsNull(_avis.Recherche!.Texte);
    }

    [TestMethod]
    public async Task TooLongSearchShouldBeRefused()
    {
        string recherche = new('a', ReferentielAvisGestion.LongueurMaxRecherche + 1);

        var ex = await Assert.ThrowsExactlyAsync<ProfilAgenceInvalideException>(
            () => _service.GetAvisAsync(Gestionnaire, recherche, 1, 10, CancellationToken.None));

        Assert.AreEqual(RegleProfilAgence.TexteTropLong, ex.Regle);
    }

    [TestMethod]
    public async Task PageShouldBeTranslatedIntoAnOffset()
    {
        var page = await _service.GetAvisAsync(Gestionnaire, null, 3, 5, CancellationToken.None);

        Assert.AreEqual(new RechercheAvisAgence(null, 10, 5), _avis.Recherche);
        Assert.AreEqual((3, 5), (page.Page, page.TaillePage));
    }

    [TestMethod]
    public async Task HugePageShouldNotOverflow()
    {
        await _service.GetAvisAsync(Gestionnaire, null, int.MaxValue, PaginationAvis.TailleMax, CancellationToken.None);

        Assert.AreEqual(int.MaxValue, _avis.Recherche!.Offset);
    }

    [TestMethod]
    [DataRow(0, 10, ParametrePaginationAvis.Page)]
    [DataRow(1, 0, ParametrePaginationAvis.TaillePage)]
    [DataRow(1, PaginationAvis.TailleMax + 1, ParametrePaginationAvis.TaillePage)]
    public async Task InvalidPaginationShouldBeRefused(int page, int taillePage, ParametrePaginationAvis parametre)
    {
        var ex = await Assert.ThrowsExactlyAsync<PaginationAvisInvalideException>(
            () => _service.GetAvisAsync(Gestionnaire, null, page, taillePage, CancellationToken.None));

        Assert.AreEqual(parametre, ex.Parametre);
        Assert.IsNull(_avis.AgenceId);
    }

    [TestMethod]
    public async Task NonManagerShouldBeRefusedBeforeAnyRead()
    {
        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.GetAvisAsync(AgentSimple, null, 1, 10, CancellationToken.None));

        Assert.IsNull(_avis.AgenceId);
        Assert.IsNull(_avisPublics.AgenceId);
    }

    [TestMethod]
    public async Task ManagerWithoutAgencyShouldBeRefused()
    {
        await Assert.ThrowsExactlyAsync<AgenceNonRattacheeException>(
            () => _service.GetAvisAsync(GestionnaireSansAgence, null, 1, 10, CancellationToken.None));
    }

    private sealed class FakeAvisGestionAgenceRepository : IAvisGestionAgenceRepository
    {
        public int? AgenceId { get; private set; }
        public RechercheAvisAgence? Recherche { get; private set; }

        public Task<ResultatRechercheAvis> RechercherAsync(
            int agenceId, RechercheAvisAgence recherche, CancellationToken cancellationToken)
        {
            (AgenceId, Recherche) = (agenceId, recherche);
            var avis = new AvisAgence { Id = 3, NomAuteur = "Marie D.", Note = 5, Commentaire = "Parfait." };
            return Task.FromResult(new ResultatRechercheAvis(7, [new AvisRecuParAgence(avis, new BienVenduAvis("APPARTEMENT", "Liège"))]));
        }
    }

    private sealed class StubAvisService : IAvisService
    {
        public int? AgenceId { get; private set; }

        public Task<PageAvis> GetByAgenceAsync(int agenceId, int page, int taillePage, CancellationToken cancellationToken = default)
        {
            AgenceId = agenceId;
            return Task.FromResult(new PageAvis { Resume = ResumePublic, Page = page, TaillePage = taillePage });
        }

        public Task<PageAvis> GetByBienAsync(int bienId, int page, int taillePage, CancellationToken cancellationToken = default) =>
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
}
