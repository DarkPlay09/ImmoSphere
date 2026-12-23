using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Core.ConditionsUtilisation;
using ImmoSphere.Domain.Core.Faq;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Exceptions.Auth;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Domain.Tests.Services;

/// <summary>Règles métier des demandes pro (UC 39), de la FAQ (UC 38) et des conditions d'utilisation (UC 36).</summary>
[TestClass]
public sealed class ContenusAdminServicesTest
{
    private const string AdminIdentity = "id-admin";
    private const string ClientIdentity = "id-client";
    private const string AgencyReference = "12";
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    private StubAdminAccesService _acces = null!;
    private FixedTimeProvider _clock = null!;
    private FakeDemandesProRepository _demandes = null!;
    private FakeNotificationDemandesPro _notifs = null!;
    private DemandesProService _demandesService = null!;

    [TestInitialize]
    public void Initialize()
    {
        _acces = new StubAdminAccesService(AdminIdentity);
        _clock = new FixedTimeProvider(NowUtc);
        _demandes = new FakeDemandesProRepository();
        _notifs = new FakeNotificationDemandesPro();
        _demandesService = new DemandesProService(_acces, _demandes, _notifs, _clock);
    }

    // ==========================================
    // DEMANDES PRO (UC 39)
    // ==========================================

    [TestMethod]
    public async Task NonAdminShouldBeRejectedOnAllContentServices()
    {
        var faq = new FaqAdminService(_acces, new FakeFaqRepository());
        var terms = new ConditionsUtilisationService(_acces, new FakeConditionsRepository(), _clock);

        await Assert.ThrowsExactlyAsync<AdminRequiredException>(
            () => _demandesService.AccepterAsync(ClientIdentity, "agence", AgencyReference));
        await Assert.ThrowsExactlyAsync<AdminRequiredException>(
            () => faq.SupprimerAsync(ClientIdentity, 1));
        await Assert.ThrowsExactlyAsync<AdminRequiredException>(
            () => terms.PublierAsync(ClientIdentity));
    }

    [TestMethod]
    public async Task RejectShouldRequireReasonBeforeTouchingRepository()
    {
        var ex = await Assert.ThrowsExactlyAsync<ContenuAdminInvalideException>(
            () => _demandesService.RefuserAsync(AdminIdentity, "agence", AgencyReference, "   "));

        Assert.AreEqual(RegleContenuAdmin.MotifRefusObligatoire, ex.Regle);
        Assert.IsNull(_demandes.LastDecision);
    }

    [TestMethod]
    public async Task RejectShouldRecordTrimmedReasonAndNotifyRequester()
    {
        _demandes.Sortie = Enregistree();

        var decision = await _demandesService.RefuserAsync(AdminIdentity, "agence", AgencyReference, "  Numéro BCE invalide  ");

        Assert.AreEqual(StatutDemandePro.Refusee, decision.Statut);
        Assert.AreEqual("Numéro BCE invalide", _demandes.LastDecision!.Motif);
        Assert.AreEqual(NowUtc, _demandes.LastDecision.DateDecisionUtc);
        Assert.AreEqual("demandeur@test", _notifs.LastEmail);
        Assert.AreEqual(StatutDemandePro.Refusee, _notifs.LastDecision!.Statut);
    }

    [TestMethod]
    public async Task AcceptShouldNormalizeReferenceAndNotifyRequester()
    {
        _demandes.Sortie = Enregistree();

        var decision = await _demandesService.AccepterAsync(AdminIdentity, "AGENCE", " 012 ");

        Assert.AreEqual(StatutDemandePro.Acceptee, decision.Statut);
        Assert.IsNull(decision.Motif);
        Assert.AreEqual(new ReferenceDemandePro(TypeDemandePro.CreationAgence, AgencyReference), _demandes.LastReference);
        Assert.AreEqual(TypeDemandePro.CreationAgence, _notifs.LastType);
    }

    [TestMethod]
    public async Task AlreadyProcessedRequestShouldThrowWithRecordedDecisionAndNoEmail()
    {
        var recorded = new DecisionDemandePro(StatutDemandePro.Acceptee, null, NowUtc.AddHours(-1));
        _demandes.Sortie = new SortieDecisionDemandePro(ResultatDecisionDemandePro.DejaTraitee, recorded, null, null, null);

        var ex = await Assert.ThrowsExactlyAsync<DemandeProDejaTraiteeException>(
            () => _demandesService.RefuserAsync(AdminIdentity, "agence", AgencyReference, "Motif"));

        Assert.AreEqual(recorded, ex.DecisionEnregistree);
        Assert.IsNull(_notifs.LastEmail);
    }

    [TestMethod]
    public async Task MalformedOrUnknownReferenceShouldBeNotFound()
    {
        await Assert.ThrowsExactlyAsync<ContenuAdminIntrouvableException>(
            () => _demandesService.AccepterAsync(AdminIdentity, "agence", "abc"));
        await Assert.ThrowsExactlyAsync<ContenuAdminIntrouvableException>(
            () => _demandesService.AccepterAsync(AdminIdentity, "notaire", "12"));
        await Assert.ThrowsExactlyAsync<ContenuAdminIntrouvableException>(
            () => _demandesService.AccepterAsync(AdminIdentity, "inconnu", AgencyReference));

        _demandes.Sortie = new SortieDecisionDemandePro(ResultatDecisionDemandePro.DemandeIntrouvable, null, null, null, null);
        await Assert.ThrowsExactlyAsync<ContenuAdminIntrouvableException>(
            () => _demandesService.AccepterAsync(AdminIdentity, "notaire", Guid.NewGuid().ToString()));
    }

    [TestMethod]
    public async Task ListShouldMapStatusFilterAndRejectUnknownFilter()
    {
        await _demandesService.ListAsync(AdminIdentity, null, null, 1, 10);
        Assert.AreEqual(StatutDemandePro.EnAttente, _demandes.LastRecherche!.Statut);

        await _demandesService.ListAsync(AdminIdentity, null, "toutes", 1, 10);
        Assert.IsNull(_demandes.LastRecherche!.Statut);

        var ex = await Assert.ThrowsExactlyAsync<ContenuAdminInvalideException>(
            () => _demandesService.ListAsync(AdminIdentity, null, "archivees", 1, 10));
        Assert.AreEqual(RegleContenuAdmin.FiltreInvalide, ex.Regle);
    }

    // ==========================================
    // FAQ (UC 38)
    // ==========================================

    [TestMethod]
    public async Task FaqTextsShouldRequireFrenchAndCompleteTranslations()
    {
        var service = new FaqAdminService(_acces, new FakeFaqRepository());

        var missingFrench = await Assert.ThrowsExactlyAsync<ContenuAdminInvalideException>(
            () => service.CreerAsync(AdminIdentity, null, Textes(("en", "Q?", "A."))));
        Assert.AreEqual(RegleContenuAdmin.QuestionObligatoire, missingFrench.Regle);

        var missingAnswer = await Assert.ThrowsExactlyAsync<ContenuAdminInvalideException>(
            () => service.CreerAsync(AdminIdentity, null, Textes(("fr", "Question ?", " "))));
        Assert.AreEqual(RegleContenuAdmin.ReponseObligatoire, missingAnswer.Regle);

        var incomplete = await Assert.ThrowsExactlyAsync<ContenuAdminInvalideException>(
            () => service.CreerAsync(AdminIdentity, null, Textes(("fr", "Question ?", "Réponse."), ("nl", "Vraag?", ""))));
        Assert.AreEqual(RegleContenuAdmin.TraductionIncomplete, incomplete.Regle);
    }

    [TestMethod]
    public async Task FaqTextsShouldKeepFilledLanguagesAndIgnoreEmptyOnes()
    {
        var service = new FaqAdminService(_acces, new FakeFaqRepository());

        var created = await service.CreerAsync(
            AdminIdentity,
            null,
            Textes(("FR", "  Question ?  ", "Réponse."), ("de", "", ""), ("en", "Question?", "Answer.")));

        CollectionAssert.AreEquivalent(new[] { "fr", "en" }, created.Textes.Keys.ToArray());
        Assert.AreEqual("Question ?", created.Textes["fr"].Question);
    }

    [TestMethod]
    public async Task FaqShouldRejectUnknownCategoryAndMissingQuestion()
    {
        var repo = new FakeFaqRepository();
        var service = new FaqAdminService(_acces, repo);

        var category = await Assert.ThrowsExactlyAsync<ContenuAdminInvalideException>(
            () => service.CreerAsync(AdminIdentity, "inconnue", Textes(("fr", "Q ?", "R."))));
        Assert.AreEqual(RegleContenuAdmin.CategorieInconnue, category.Regle);

        await Assert.ThrowsExactlyAsync<ContenuAdminIntrouvableException>(
            () => service.ModifierAsync(AdminIdentity, 999, null, Textes(("fr", "Q ?", "R."))));
        await Assert.ThrowsExactlyAsync<ContenuAdminIntrouvableException>(
            () => service.SupprimerAsync(AdminIdentity, 999));

        var created = await service.CreerAsync(AdminIdentity, FakeFaqRepository.KnownCategory, Textes(("fr", "Q ?", "R.")));
        Assert.AreEqual(FakeFaqRepository.KnownCategory, created.CodeCategorie);
    }

    // ==========================================
    // CONDITIONS D'UTILISATION (UC 36)
    // ==========================================

    [TestMethod]
    public async Task TermsDraftShouldRequireFrenchText()
    {
        var repo = new FakeConditionsRepository();
        var service = new ConditionsUtilisationService(_acces, repo, _clock);

        var ex = await Assert.ThrowsExactlyAsync<ContenuAdminInvalideException>(
            () => service.EnregistrerBrouillonAsync(AdminIdentity, Contenus(("fr", "   "), ("en", "Terms"))));

        Assert.AreEqual(RegleContenuAdmin.ConditionsTexteObligatoire, ex.Regle);
        Assert.IsNull(repo.LastDraft);
    }

    [TestMethod]
    public async Task TermsDraftShouldKeepOnlySupportedNonEmptyLanguages()
    {
        var repo = new FakeConditionsRepository();
        var service = new ConditionsUtilisationService(_acces, repo, _clock);

        await service.EnregistrerBrouillonAsync(
            AdminIdentity,
            Contenus(("fr", " Conditions "), ("nl", ""), ("es", "Condiciones")));

        CollectionAssert.AreEquivalent(new[] { "fr" }, repo.LastDraft!.Keys.ToArray());
        Assert.AreEqual("Conditions", repo.LastDraft["fr"]);
    }

    [TestMethod]
    public async Task TermsPublicationShouldMapRepositoryResults()
    {
        var repo = new FakeConditionsRepository();
        var service = new ConditionsUtilisationService(_acces, repo, _clock);

        repo.PublishResult = (ResultatPublicationConditions.AucunBrouillon, null);
        await Assert.ThrowsExactlyAsync<BrouillonConditionsAbsentException>(() => service.PublierAsync(AdminIdentity));

        repo.PublishResult = (ResultatPublicationConditions.TexteFrancaisVide, null);
        var empty = await Assert.ThrowsExactlyAsync<ContenuAdminInvalideException>(() => service.PublierAsync(AdminIdentity));
        Assert.AreEqual(RegleContenuAdmin.ConditionsTexteObligatoire, empty.Regle);

        var published = new VersionConditionsUtilisation(3, new Dictionary<string, string> { ["fr"] = "Texte" }, NowUtc, NowUtc);
        repo.PublishResult = (ResultatPublicationConditions.Publiee, published);
        Assert.AreEqual(published, await service.PublierAsync(AdminIdentity));
        Assert.AreEqual(NowUtc, repo.LastPublishNow);
    }

    [TestMethod]
    public async Task PublicTermsShouldFallBackToFrenchForUnknownLanguage()
    {
        var repo = new FakeConditionsRepository();
        var service = new ConditionsUtilisationService(_acces, repo, _clock);

        await service.GetPublieesAsync("es");

        Assert.AreEqual("fr", repo.LastPublicLanguage);
    }

    // ==========================================
    // TABLEAU DE BORD & NOTIFICATIONS
    // ==========================================

    [TestMethod]
    public async Task DashboardServiceShouldRequireAdminAndAssembleCountersAndLists()
    {
        var dashboardRepo = new FakeTableauDeBordRepository
        {
            ModerationCounters = new CompteursAdmin(0, 2, 3, 1),
            RecentReports =
            [
                new SignalementRecent(TypeSignalementRecent.Annonce, 10, "Villa", "MISLEADING_CONTENT", "Faux", NowUtc, 2, PrioriteModeration.Haute),
            ],
        };
        _demandes.PendingCount = 4;
        _demandes.RecentPending =
        [
            new DemandeProResume(TypeDemandePro.CreationAgence, "12", "Léa", "Dupont", "Agence Horizon", "Liège", "4000", NowUtc, StatutDemandePro.EnAttente),
        ];

        var service = new TableauDeBordAdminService(_acces, _demandes, dashboardRepo);

        await Assert.ThrowsExactlyAsync<AdminRequiredException>(() => service.GetAsync(ClientIdentity));
        await Assert.ThrowsExactlyAsync<AdminRequiredException>(() => service.GetCompteursAsync(ClientIdentity));

        var dashboard = await service.GetAsync(AdminIdentity);
        Assert.AreEqual(4, dashboard.Compteurs.DemandesPro);
        Assert.AreEqual(2, dashboard.Compteurs.UtilisateursSignales);
        Assert.AreEqual(3, dashboard.Compteurs.AnnoncesSignalees);
        Assert.AreEqual(1, dashboard.Compteurs.AvisSignales);
        Assert.AreEqual(1, dashboard.DemandesRecentes.Count);
        Assert.AreEqual(1, dashboard.SignalementsRecents.Count);

        var counters = await service.GetCompteursAsync(AdminIdentity);
        Assert.AreEqual(4, counters.DemandesPro);
    }

    [TestMethod]
    public async Task NotificationServiceShouldSendDecisionEmailsAndSwallowSmtpErrors()
    {
        var email = new FakeEmailService();
        var service = new NotificationDemandesProService(email, NullLogger<NotificationDemandesProService>.Instance);

        await service.NotifierDecisionAsync(
            "lea@example.test",
            "Léa",
            TypeDemandePro.CreationAgence,
            "Agence <Horizon>",
            new DecisionDemandePro(StatutDemandePro.Refusee, "Motif <script>", NowUtc));

        Assert.AreEqual("lea@example.test", email.LastTo);
        Assert.AreEqual(EmailType.AgencyRejected, email.LastMessage!.Type);
        Assert.AreEqual("Agence <Horizon>", email.LastMessage.Name);
        Assert.AreEqual("Motif <script>", email.LastMessage.Reason);

        email.ThrowOnSend = true;
        await service.NotifierDecisionAsync(
            "notaire@example.test",
            "Élodie",
            TypeDemandePro.VerificationNotaire,
            "Laurent",
            new DecisionDemandePro(StatutDemandePro.Acceptee, null, NowUtc));
    }

    // ==========================================
    // OUTILS
    // ==========================================

    private static SortieDecisionDemandePro Enregistree() => new(
        ResultatDecisionDemandePro.Enregistree,
        null,
        "demandeur@test",
        "Lea",
        "Agence Horizon");

    private static Dictionary<string, TexteFaq?> Textes(params (string Langue, string Question, string Reponse)[] textes) =>
        textes.ToDictionary(t => t.Langue, t => (TexteFaq?)new TexteFaq(t.Question, t.Reponse));

    private static Dictionary<string, string?> Contenus(params (string Langue, string Texte)[] contenus) =>
        contenus.ToDictionary(c => c.Langue, c => (string?)c.Texte);

    private sealed class StubAdminAccesService(string allowedId) : IAdminAccesService
    {
        public Task<AccesAdministrateur> ExigerAccesAsync(string id, CancellationToken ct = default) =>
            id == allowedId
                ? Task.FromResult(new AccesAdministrateur(1, id, "Admin", "Test", "admin@test"))
                : throw new AdminRequiredException();
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeNotificationDemandesPro : INotificationDemandesProService
    {
        public string? LastEmail { get; private set; }
        public TypeDemandePro? LastType { get; private set; }
        public DecisionDemandePro? LastDecision { get; private set; }

        public Task NotifierDecisionAsync(string email, string prenom, TypeDemandePro type, string entiteNom, DecisionDemandePro decision)
        {
            LastEmail = email;
            LastType = type;
            LastDecision = decision;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeDemandesProRepository : IDemandesProRepository
    {
        public SortieDecisionDemandePro Sortie { get; set; } =
            new(ResultatDecisionDemandePro.DemandeIntrouvable, null, null, null, null);
        public int PendingCount { get; set; }
        public IReadOnlyList<DemandeProResume> RecentPending { get; set; } = [];
        public DecisionDemandePro? LastDecision { get; private set; }
        public ReferenceDemandePro? LastReference { get; private set; }
        public RechercheDemandesPro? LastRecherche { get; private set; }

        public Task<PageDemandesPro> ListAsync(RechercheDemandesPro recherche, CancellationToken ct = default)
        {
            LastRecherche = recherche;
            return Task.FromResult(new PageDemandesPro([], 0, recherche.Page, recherche.TaillePage, 0, new CompteursDemandesPro(0, 0, 0)));
        }

        public Task<IReadOnlyList<DemandeProResume>> ListRecentesEnAttenteAsync(int nombre, CancellationToken ct = default) =>
            Task.FromResult(RecentPending);

        public Task<int> CountEnAttenteAsync(CancellationToken ct = default) => Task.FromResult(PendingCount);

        public Task<DemandeProDetail?> GetDetailAsync(ReferenceDemandePro reference, CancellationToken ct = default) =>
            Task.FromResult<DemandeProDetail?>(null);

        public Task<FichierJustificatif?> GetJustificatifAsync(ReferenceDemandePro reference, int justificatifId, CancellationToken ct = default) =>
            Task.FromResult<FichierJustificatif?>(null);

        public Task<SortieDecisionDemandePro> DeciderAsync(
            ReferenceDemandePro reference,
            int adminId,
            DecisionDemandePro decision,
            CancellationToken ct = default)
        {
            LastReference = reference;
            LastDecision = decision;
            return Task.FromResult(Sortie);
        }
    }

    private sealed class FakeFaqRepository : IFaqAdminRepository
    {
        public const string KnownCategory = "recherche";

        public Task<PageQuestionsFaqAdmin> ListAsync(RechercheFaqAdmin recherche, CancellationToken ct = default) =>
            Task.FromResult(new PageQuestionsFaqAdmin([], 0, 1, 10, 0, []));

        public Task<bool> CategorieExisteAsync(string codeCategorie, CancellationToken ct = default) =>
            Task.FromResult(codeCategorie == KnownCategory);

        public Task<QuestionFaqAdmin> CreerAsync(int adminId, SaisieQuestionFaq saisie, CancellationToken ct = default) =>
            Task.FromResult(new QuestionFaqAdmin(1, saisie.CodeCategorie, saisie.Textes));

        public Task<QuestionFaqAdmin?> ModifierAsync(int id, SaisieQuestionFaq saisie, CancellationToken ct = default) =>
            Task.FromResult<QuestionFaqAdmin?>(null);

        public Task<bool> SupprimerAsync(int id, CancellationToken ct = default) => Task.FromResult(false);
    }

    private sealed class FakeConditionsRepository : IConditionsUtilisationRepository
    {
        public IReadOnlyDictionary<string, string>? LastDraft { get; private set; }
        public string? LastPublicLanguage { get; private set; }
        public DateTimeOffset? LastPublishNow { get; private set; }
        public (ResultatPublicationConditions, VersionConditionsUtilisation?) PublishResult { get; set; } =
            (ResultatPublicationConditions.AucunBrouillon, null);

        public Task<EtatConditionsUtilisation> GetEtatAsync(CancellationToken ct = default) =>
            Task.FromResult(new EtatConditionsUtilisation(null, null));

        public Task<ConditionsUtilisationPubliees?> GetPublieesAsync(string codeLangue, CancellationToken ct = default)
        {
            LastPublicLanguage = codeLangue;
            return Task.FromResult<ConditionsUtilisationPubliees?>(null);
        }

        public Task<VersionConditionsUtilisation> EnregistrerBrouillonAsync(
            int adminId,
            IReadOnlyDictionary<string, string> contenus,
            DateTimeOffset nowUtc,
            CancellationToken ct = default)
        {
            LastDraft = contenus;
            return Task.FromResult(new VersionConditionsUtilisation(1, contenus, nowUtc, null));
        }

        public Task<(ResultatPublicationConditions Resultat, VersionConditionsUtilisation? Version)> PublierBrouillonAsync(
            int adminId,
            DateTimeOffset nowUtc,
            CancellationToken ct = default)
        {
            LastPublishNow = nowUtc;
            return Task.FromResult(PublishResult);
        }
    }

    private sealed class FakeTableauDeBordRepository : ITableauDeBordAdminRepository
    {
        public CompteursAdmin ModerationCounters { get; set; } = new(0, 0, 0, 0);
        public IReadOnlyList<SignalementRecent> RecentReports { get; set; } = [];

        public Task<CompteursAdmin> GetCompteursModerationAsync(CancellationToken ct = default) =>
            Task.FromResult(ModerationCounters);

        public Task<IReadOnlyList<SignalementRecent>> ListSignalementsRecentsAsync(int nombre, CancellationToken ct = default) =>
            Task.FromResult(RecentReports);
    }

    private sealed class FakeEmailService : IEmailService
    {
        public bool ThrowOnSend { get; set; }
        public string? LastTo { get; private set; }
        public EmailMessage? LastMessage { get; private set; }

        public Task SendEmailAsync(string toEmail, EmailMessage message)
        {
            if (ThrowOnSend)
            {
                throw new InvalidOperationException("SMTP indisponible");
            }

            LastTo = toEmail;
            LastMessage = message;
            return Task.CompletedTask;
        }
    }
}
