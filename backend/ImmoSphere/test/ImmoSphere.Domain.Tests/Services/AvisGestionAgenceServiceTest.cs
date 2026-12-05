using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Tests.Services;

/// <summary>Avis clients et réponses officielles de l'agence du gestionnaire (UC26, US 26.6 + UC23).</summary>
[TestClass]
public sealed class AvisGestionAgenceServiceTest
{
    private const string Gestionnaire = "identity-gestionnaire";
    private const string AgentSimple = "identity-agent";
    private const string GestionnaireSansAgence = "identity-sans-agence";
    private const int AgenceId = 1;
    private static readonly DateTime NowUtc = new(2026, 12, 5, 10, 30, 0, DateTimeKind.Utc);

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
        _service = new AvisGestionAgenceService(_gestion, _avis, _avisPublics, new FixedTimeProvider(NowUtc));
    }

    [TestMethod]
    public async Task GetShouldReadTheReviewsOfTheManagersOwnAgency()
    {
        var page = await _service.GetAvisAsync(Gestionnaire, null, null, 1, 10, CancellationToken.None);

        Assert.AreEqual(AgenceId, _avis.AgenceId);
        Assert.AreEqual(AgenceId, _avisPublics.AgenceId);
        Assert.AreEqual(1, page.Avis.Count);
        Assert.AreEqual(7, page.NombreResultats);
    }

    [TestMethod]
    public async Task SummaryShouldBeExactlyTheOneOfThePublicReviewsPage()
    {
        var page = await _service.GetAvisAsync(Gestionnaire, "meuse", null, 1, 10, CancellationToken.None);

        // Résumé non filtré par la recherche, calculé par le service partagé (UC9 et UC37).
        Assert.AreSame(ResumePublic, page.Resume);
        Assert.AreEqual(4.2, page.Resume.NoteMoyenne);
    }

    [TestMethod]
    public async Task EngagementShouldComputeAnsweredUnansweredAndResponseRate()
    {
        _avis.NombreRepondus = 3;

        var page = await _service.GetAvisAsync(Gestionnaire, null, null, 1, 10, CancellationToken.None);

        Assert.AreEqual(new EngagementAvis(4, 3, 1, 75), page.Engagement);
    }

    [TestMethod]
    [DataRow(null, StatutReponseAvis.Tous)]
    [DataRow("tous", StatutReponseAvis.Tous)]
    [DataRow("sans_reponse", StatutReponseAvis.SansReponse)]
    [DataRow("AVEC_REPONSE", StatutReponseAvis.AvecReponse)]
    public async Task StatusFilterShouldBeParsedAndForwarded(string? statut, StatutReponseAvis attendu)
    {
        await _service.GetAvisAsync(Gestionnaire, null, statut, 1, 10, CancellationToken.None);

        Assert.AreEqual(attendu, _avis.Recherche!.Statut);
    }

    [TestMethod]
    public async Task UnknownStatusFilterShouldBeRefused()
    {
        var ex = await Assert.ThrowsExactlyAsync<ProfilAgenceInvalideException>(
            () => _service.GetAvisAsync(Gestionnaire, null, "archive", 1, 10, CancellationToken.None));

        Assert.AreEqual(RegleProfilAgence.ValeurInconnue, ex.Regle);
        Assert.IsNull(_avis.AgenceId);
    }

    [TestMethod]
    public async Task SearchShouldBeTrimmedAndBlankSearchShouldMeanNoFilter()
    {
        await _service.GetAvisAsync(Gestionnaire, "  Marie ", null, 1, 10, CancellationToken.None);
        Assert.AreEqual("Marie", _avis.Recherche!.Texte);

        await _service.GetAvisAsync(Gestionnaire, "   ", null, 1, 10, CancellationToken.None);
        Assert.IsNull(_avis.Recherche!.Texte);
    }

    [TestMethod]
    public async Task TooLongSearchShouldBeRefused()
    {
        string recherche = new('a', ReferentielAvisGestion.LongueurMaxRecherche + 1);

        var ex = await Assert.ThrowsExactlyAsync<ProfilAgenceInvalideException>(
            () => _service.GetAvisAsync(Gestionnaire, recherche, null, 1, 10, CancellationToken.None));

        Assert.AreEqual(RegleProfilAgence.TexteTropLong, ex.Regle);
    }

    [TestMethod]
    public async Task PageShouldBeTranslatedIntoAnOffset()
    {
        var page = await _service.GetAvisAsync(Gestionnaire, null, null, 3, 5, CancellationToken.None);

        Assert.AreEqual(new RechercheAvisAgence(null, 10, 5, StatutReponseAvis.Tous), _avis.Recherche);
        Assert.AreEqual((3, 5), (page.Page, page.TaillePage));
    }

    [TestMethod]
    public async Task HugePageShouldNotOverflow()
    {
        await _service.GetAvisAsync(Gestionnaire, null, null, int.MaxValue, PaginationAvis.TailleMax, CancellationToken.None);

        Assert.AreEqual(int.MaxValue, _avis.Recherche!.Offset);
    }

    [TestMethod]
    [DataRow(0, 10, ParametrePaginationAvis.Page)]
    [DataRow(1, 0, ParametrePaginationAvis.TaillePage)]
    [DataRow(1, PaginationAvis.TailleMax + 1, ParametrePaginationAvis.TaillePage)]
    public async Task InvalidPaginationShouldBeRefused(int page, int taillePage, ParametrePaginationAvis parametre)
    {
        var ex = await Assert.ThrowsExactlyAsync<PaginationAvisInvalideException>(
            () => _service.GetAvisAsync(Gestionnaire, null, null, page, taillePage, CancellationToken.None));

        Assert.AreEqual(parametre, ex.Parametre);
        Assert.IsNull(_avis.AgenceId);
    }

    [TestMethod]
    public async Task NonManagerShouldBeRefusedBeforeAnyRead()
    {
        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.GetAvisAsync(AgentSimple, null, null, 1, 10, CancellationToken.None));

        Assert.IsNull(_avis.AgenceId);
        Assert.IsNull(_avisPublics.AgenceId);
    }

    [TestMethod]
    public async Task ManagerWithoutAgencyShouldBeRefused()
    {
        await Assert.ThrowsExactlyAsync<AgenceNonRattacheeException>(
            () => _service.GetAvisAsync(GestionnaireSansAgence, null, null, 1, 10, CancellationToken.None));
    }

    [TestMethod]
    public async Task PublishReplyShouldTrimTextAndUseServerTimestamp()
    {
        var reponse = await _service.PublierReponseAsync(Gestionnaire, 12, "  Merci pour votre retour !  ", CancellationToken.None);

        Assert.AreEqual((AgenceId, 12, "Merci pour votre retour !", NowUtc),
            (_avis.AgenceId, _avis.ReponseAvisId, _avis.ReponseTexte, _avis.ReponseDate));
        Assert.AreEqual("Merci pour votre retour !", reponse.Texte);
        Assert.AreEqual(NowUtc, reponse.DatePublication);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   \t\n  ")]
    public async Task PublishReplyWithBlankTextShouldBeRefused(string? texte)
    {
        var ex = await Assert.ThrowsExactlyAsync<ReponseAvisInvalideException>(
            () => _service.PublierReponseAsync(Gestionnaire, 12, texte, CancellationToken.None));

        Assert.AreEqual(RegleReponseAvis.TexteRequis, ex.Regle);
        Assert.IsNull(_avis.ReponseAvisId);
    }

    [TestMethod]
    public async Task PublishReplyTooLongShouldBeRefused()
    {
        string tropLong = new('a', ReferentielAvisGestion.LongueurMaxReponse + 1);

        var ex = await Assert.ThrowsExactlyAsync<ReponseAvisInvalideException>(
            () => _service.PublierReponseAsync(Gestionnaire, 12, tropLong, CancellationToken.None));

        Assert.AreEqual(RegleReponseAvis.TexteTropLong, ex.Regle);
        Assert.IsNull(_avis.ReponseAvisId);
    }

    [TestMethod]
    public async Task PublishReplyOnOtherAgencyReviewShouldFailWithNotFound()
    {
        _avis.ErreurReponse = new AvisAgenceIntrouvableException(99);

        await Assert.ThrowsExactlyAsync<AvisAgenceIntrouvableException>(
            () => _service.PublierReponseAsync(Gestionnaire, 99, "Merci.", CancellationToken.None));
    }

    [TestMethod]
    public async Task PublishSecondReplyShouldBeRefusedWithConflict()
    {
        _avis.ErreurReponse = new AvisDejaReponduException(12);

        await Assert.ThrowsExactlyAsync<AvisDejaReponduException>(
            () => _service.PublierReponseAsync(Gestionnaire, 12, "Seconde réponse.", CancellationToken.None));
    }

    [TestMethod]
    public async Task UpdateReplyShouldTrimTextAndUseServerTimestamp()
    {
        var reponse = await _service.ModifierReponseAsync(Gestionnaire, 12, "  Réponse mise à jour. ", CancellationToken.None);

        Assert.AreEqual((AgenceId, 12, "Réponse mise à jour.", NowUtc),
            (_avis.AgenceId, _avis.ReponseAvisId, _avis.ReponseTexte, _avis.ReponseDate));
        Assert.AreEqual(NowUtc, reponse.DateModification);
    }

    [TestMethod]
    public async Task EngagementWithZeroReviewsShouldReturnZeroPercent()
    {
        Assert.AreEqual(new EngagementAvis(0, 0, 0, 0), EngagementAvis.Calculer(0, 0));
    }

    private sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utcNow, TimeSpan.Zero);
    }

    private sealed class FakeAvisGestionAgenceRepository : IAvisGestionAgenceRepository
    {
        public int? AgenceId { get; private set; }
        public RechercheAvisAgence? Recherche { get; private set; }
        public int NombreRepondus { get; set; } = 2;
        public int? ReponseAvisId { get; private set; }
        public string? ReponseTexte { get; private set; }
        public DateTime? ReponseDate { get; private set; }
        public Exception? ErreurReponse { get; set; }

        public Task<ResultatRechercheAvis> RechercherAsync(
            int agenceId, RechercheAvisAgence recherche, CancellationToken cancellationToken)
        {
            (AgenceId, Recherche) = (agenceId, recherche);
            var avis = new AvisAgence { Id = 3, NomAuteur = "Marie D.", Note = 5, Commentaire = "Parfait." };
            return Task.FromResult(new ResultatRechercheAvis(7, [new AvisRecuParAgence(avis, new BienVenduAvis("APPARTEMENT", "Liège"))]));
        }

        public Task<int> CompterAvisRepondusAsync(int agenceId, CancellationToken cancellationToken)
        {
            AgenceId = agenceId;
            return Task.FromResult(NombreRepondus);
        }

        public Task<ReponseAvis> PublierReponseAsync(
            int agenceId, int avisId, string identityUserId, string texte, DateTime datePublicationUtc, CancellationToken cancellationToken)
        {
            (AgenceId, ReponseAvisId, ReponseTexte, ReponseDate) = (agenceId, avisId, texte, datePublicationUtc);
            if (ErreurReponse is not null)
            {
                return Task.FromException<ReponseAvis>(ErreurReponse);
            }

            return Task.FromResult(new ReponseAvis(texte, "Immo Meuse", datePublicationUtc, null));
        }

        public Task<ReponseAvis> ModifierReponseAsync(
            int agenceId, int avisId, string identityUserId, string texte, DateTime dateModificationUtc, CancellationToken cancellationToken)
        {
            (AgenceId, ReponseAvisId, ReponseTexte, ReponseDate) = (agenceId, avisId, texte, dateModificationUtc);
            if (ErreurReponse is not null)
            {
                return Task.FromException<ReponseAvis>(ErreurReponse);
            }

            return Task.FromResult(new ReponseAvis(texte, "Immo Meuse", dateModificationUtc.AddDays(-2), dateModificationUtc));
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
