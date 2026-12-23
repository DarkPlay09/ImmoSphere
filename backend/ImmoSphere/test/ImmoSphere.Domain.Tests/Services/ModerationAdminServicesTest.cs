using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Exceptions.Auth;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Auth;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Tests.Services;

/// <summary>Règles métier de la modération administrateur (UC 32, 33, 34) et blocage à la connexion (règle 3).</summary>
[TestClass]
public sealed class ModerationAdminServicesTest
{
    private const string AdminIdentity = "id-admin";
    private const string ClientIdentity = "id-client";
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    private StubAdminAccesService _acces = null!;
    private FakeNotificationModeration _notifs = null!;
    private FixedModerationTimeProvider _clock = null!;

    [TestInitialize]
    public void Initialize()
    {
        _acces = new StubAdminAccesService(AdminIdentity);
        _notifs = new FakeNotificationModeration();
        _clock = new FixedModerationTimeProvider(NowUtc);
    }

    [TestMethod]
    public async Task NonAdminShouldBeRejectedOnAllModerationServices()
    {
        var usersSvc = new ModerationUtilisateursService(_acces, new FakeUsersRepo(), _notifs, _clock);
        var listingsSvc = new ModerationAnnoncesService(_acces, new FakeListingsRepo(), _notifs, _clock);
        var reviewsSvc = new ModerationAvisService(_acces, new FakeReviewsRepo(), _notifs, _clock);

        await Assert.ThrowsExactlyAsync<AdminRequiredException>(
            () => usersSvc.ListAsync(ClientIdentity, null, null, null, null, null, 1, 10));
        await Assert.ThrowsExactlyAsync<AdminRequiredException>(
            () => listingsSvc.RetirerAnnonceAsync(ClientIdentity, 1, "Motif"));
        await Assert.ThrowsExactlyAsync<AdminRequiredException>(
            () => reviewsSvc.SupprimerAvisAsync(ClientIdentity, 1, "Motif"));
    }

    [TestMethod]
    public async Task PriorityThresholdShouldBeHighStartingAtTwoReports()
    {
        Assert.AreEqual(2, ReglesModerationAdmin.SeuilPrioriteHaute);
        Assert.AreEqual(PrioriteModeration.Normale, ReglesModerationAdmin.EvaluerPriorite(0));
        Assert.AreEqual(PrioriteModeration.Normale, ReglesModerationAdmin.EvaluerPriorite(1));
        Assert.AreEqual(PrioriteModeration.Haute, ReglesModerationAdmin.EvaluerPriorite(2));
        Assert.AreEqual(PrioriteModeration.Haute, ReglesModerationAdmin.EvaluerPriorite(5));
        await Task.CompletedTask;
    }

    [TestMethod]
    public async Task WarnShouldRequireMessageRejectAdminAndSendEmail()
    {
        var repo = new FakeUsersRepo();
        var service = new ModerationUtilisateursService(_acces, repo, _notifs, _clock);

        var exEmpty = await Assert.ThrowsExactlyAsync<ModerationValidationException>(
            () => service.AvertirAsync(AdminIdentity, 5, "   "));
        Assert.AreEqual(RegleModerationInvalide.MessageObligatoire, exEmpty.Regle);

        repo.AvertirResult = (new CibleModerationUtilisateur(2, "Admin", "One", "a@test", true), null);
        var exAdmin = await Assert.ThrowsExactlyAsync<ModerationConflitException>(
            () => service.AvertirAsync(AdminIdentity, 2, "Message"));
        Assert.AreEqual(ConflitModeration.ModerationAdminInterdite, exAdmin.Conflit);

        repo.AvertirResult = (
            new CibleModerationUtilisateur(5, "Lucas", "Martin", "lucas@test", false),
            new AvertissementUtilisateur(1, "Merci de respecter les règles.", NowUtc));
        var warn = await service.AvertirAsync(AdminIdentity, 5, "  Merci de respecter les règles.  ");

        Assert.AreEqual(1, warn.Id);
        Assert.AreEqual("lucas@test", _notifs.LastWarnEmail);
    }

    [TestMethod]
    public async Task SuspendShouldValidateTypeDurationReasonAndNotify()
    {
        var repo = new FakeUsersRepo();
        var service = new ModerationUtilisateursService(_acces, repo, _notifs, _clock);

        var exType = await Assert.ThrowsExactlyAsync<ModerationValidationException>(
            () => service.SuspendreAsync(AdminIdentity, 5, "INCONNU", 7, "Motif"));
        Assert.AreEqual(RegleModerationInvalide.TypeSuspensionInvalide, exType.Regle);

        var exReason = await Assert.ThrowsExactlyAsync<ModerationValidationException>(
            () => service.SuspendreAsync(AdminIdentity, 5, "TEMPORAIRE", 7, " "));
        Assert.AreEqual(RegleModerationInvalide.MotifObligatoire, exReason.Regle);

        var exDuration = await Assert.ThrowsExactlyAsync<ModerationValidationException>(
            () => service.SuspendreAsync(AdminIdentity, 5, "TEMPORAIRE", 0, "Motif"));
        Assert.AreEqual(RegleModerationInvalide.DureeSuspensionInvalide, exDuration.Regle);

        var expectedEnd = NowUtc.AddDays(14);
        repo.SuspendResult = (
            ResultatSuspensionUtilisateur.Suspendu,
            new CibleModerationUtilisateur(5, "Lucas", "Martin", "lucas@test", false),
            new SuspensionActive(10, TypeSuspension.Temporaire, "Spam répété", NowUtc, expectedEnd));

        var susp = await service.SuspendreAsync(AdminIdentity, 5, "TEMPORAIRE", 14, "Spam répété");

        Assert.AreEqual(expectedEnd, repo.LastDateFin);
        Assert.AreEqual(TypeSuspension.Temporaire, susp.Type);
        Assert.AreEqual("lucas@test", _notifs.LastSuspendEmail);

        repo.SuspendResult = (ResultatSuspensionUtilisateur.AdministrateurInterdit, null, null);
        var exAdmin = await Assert.ThrowsExactlyAsync<ModerationConflitException>(
            () => service.SuspendreAsync(AdminIdentity, 1, "DEFINITIVE", null, "Motif"));
        Assert.AreEqual(ConflitModeration.ModerationAdminInterdite, exAdmin.Conflit);
    }

    [TestMethod]
    public async Task ReactivateShouldRejectNonSuspendedAndNotifyWhenReactivated()
    {
        var repo = new FakeUsersRepo();
        var service = new ModerationUtilisateursService(_acces, repo, _notifs, _clock);

        repo.ReactivateResult = (ResultatReactivationUtilisateur.NonSuspendu, null);
        var ex = await Assert.ThrowsExactlyAsync<ModerationConflitException>(
            () => service.ReactiverAsync(AdminIdentity, 5));
        Assert.AreEqual(ConflitModeration.UtilisateurNonSuspendu, ex.Conflit);

        repo.ReactivateResult = (
            ResultatReactivationUtilisateur.Reactive,
            new CibleModerationUtilisateur(5, "Lucas", "Martin", "lucas@test", false));
        await service.ReactiverAsync(AdminIdentity, 5);
        Assert.AreEqual("lucas@test", _notifs.LastReactivateEmail);
    }

    [TestMethod]
    public async Task ListingRemovalShouldRequireReasonHandleAlreadyRemovedAndNotify()
    {
        var repo = new FakeListingsRepo();
        var service = new ModerationAnnoncesService(_acces, repo, _notifs, _clock);

        var exEmpty = await Assert.ThrowsExactlyAsync<ModerationValidationException>(
            () => service.RetirerAnnonceAsync(AdminIdentity, 10, ""));
        Assert.AreEqual(RegleModerationInvalide.MotifObligatoire, exEmpty.Regle);

        var existingDecision = new DecisionModeration("Déjà traitée", NowUtc.AddHours(-1));
        repo.RemoveResult = new SortieRetraitAnnonce(
            ResultatRetraitAnnonce.DejaRetiree, existingDecision, "Maison", null, null);
        var exConflict = await Assert.ThrowsExactlyAsync<ModerationConflitException>(
            () => service.RetirerAnnonceAsync(AdminIdentity, 10, "Motif"));
        Assert.AreEqual(ConflitModeration.AnnonceDejaRetiree, exConflict.Conflit);
        Assert.AreEqual("Déjà traitée", exConflict.DecisionEnregistree?.Motif);

        var decision = new DecisionModeration("Photos trompeuses", NowUtc);
        repo.RemoveResult = new SortieRetraitAnnonce(
            ResultatRetraitAnnonce.Retiree, decision, "Villa Liège", "annonceur@test", "Marc");
        var res = await service.RetirerAnnonceAsync(AdminIdentity, 10, "Photos trompeuses");

        Assert.AreEqual("Photos trompeuses", res.Motif);
        Assert.AreEqual("annonceur@test", _notifs.LastListingEmail);
    }

    [TestMethod]
    public async Task ReviewDeletionShouldRequireReasonReturnRecalculatedAverageAndHandleConflict()
    {
        var repo = new FakeReviewsRepo();
        var service = new ModerationAvisService(_acces, repo, _notifs, _clock);

        var exEmpty = await Assert.ThrowsExactlyAsync<ModerationValidationException>(
            () => service.SupprimerAvisAsync(AdminIdentity, 42, "   "));
        Assert.AreEqual(RegleModerationInvalide.MotifObligatoire, exEmpty.Regle);

        var existing = new DecisionModeration("Propos diffamatoires", NowUtc.AddMinutes(-30));
        repo.DeleteResult = new SortieSuppressionAvis(
            ResultatSuppressionAvisStatut.DejaSupprime, existing, null, null, "Horizon Immo", null, 0);
        var exConflict = await Assert.ThrowsExactlyAsync<ModerationConflitException>(
            () => service.SupprimerAvisAsync(AdminIdentity, 42, "Motif"));
        Assert.AreEqual(ConflitModeration.AvisDejaSupprime, exConflict.Conflit);
        Assert.AreEqual("Propos diffamatoires", exConflict.DecisionEnregistree?.Motif);

        repo.DeleteResult = new SortieSuppressionAvis(
            ResultatSuppressionAvisStatut.Supprime,
            new DecisionModeration("Propos inappropriés", NowUtc),
            "auteur@test", "Marie", "Horizon Immo", 4.5, 4);

        var res = await service.SupprimerAvisAsync(AdminIdentity, 42, "Propos inappropriés");

        Assert.AreEqual(4.5, res.NouvelleNoteMoyenne);
        Assert.AreEqual(4, res.NouveauNombreAvis);
        Assert.AreEqual("auteur@test", _notifs.LastReviewEmail);
    }

    [TestMethod]
    public async Task LoginShouldBlockSuspendedAccountAndAllowAfterExpiration()
    {
        var suspRepo = new FakeVerificationSuspensionRepository
        {
            ActiveByEmail = new SuspensionActive(1, TypeSuspension.Temporaire, "Spam", NowUtc.AddDays(-1), NowUtc.AddDays(5)),
        };
        var loginService = new LoginService(
            new FakeUserRepository(),
            new FakeTokenService(),
            new FakePasswordResetRepository(),
            new FakeEmailService(),
            suspRepo,
            _clock);

        var ex = await Assert.ThrowsExactlyAsync<LoginException.AccountSuspended>(
            () => loginService.Login("user@test", "Secret123!", false));
        Assert.AreEqual(ReglesModerationAdmin.TypeSuspensionTemporaire, ex.SuspensionType);
        Assert.AreEqual(NowUtc.AddDays(5), ex.DateFinUtc);

        suspRepo.ActiveByEmail = null;
        var token = await loginService.Login("user@test", "Secret123!", false);
        Assert.AreEqual("jwt-token", token);
    }

    private sealed class StubAdminAccesService(string allowedId) : IAdminAccesService
    {
        public Task<AccesAdministrateur> ExigerAccesAsync(string id, CancellationToken ct = default) =>
            id == allowedId
                ? Task.FromResult(new AccesAdministrateur(1, id, "Admin", "Test", "admin@test"))
                : throw new AdminRequiredException();
    }

    private sealed class FixedModerationTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeNotificationModeration : INotificationModerationService
    {
        public string? LastWarnEmail { get; private set; }
        public string? LastSuspendEmail { get; private set; }
        public string? LastReactivateEmail { get; private set; }
        public string? LastListingEmail { get; private set; }
        public string? LastReviewEmail { get; private set; }

        public Task NotifierAvertissementAsync(string email, string prenom, string message) { LastWarnEmail = email; return Task.CompletedTask; }
        public Task NotifierSuspensionAsync(string email, string prenom, TypeSuspension type, DateTimeOffset? dateFinUtc, string motif) { LastSuspendEmail = email; return Task.CompletedTask; }
        public Task NotifierReactivationAsync(string email, string prenom) { LastReactivateEmail = email; return Task.CompletedTask; }
        public Task NotifierRetraitAnnonceAsync(string email, string prenom, string titreAnnonce, string motif) { LastListingEmail = email; return Task.CompletedTask; }
        public Task NotifierSuppressionAvisAsync(string email, string prenom, string profilEvalueNom, string motif) { LastReviewEmail = email; return Task.CompletedTask; }
    }

    private sealed class FakeUsersRepo : IModerationUtilisateursRepository
    {
        public (CibleModerationUtilisateur?, AvertissementUtilisateur?) AvertirResult { get; set; }
        public (ResultatSuspensionUtilisateur, CibleModerationUtilisateur?, SuspensionActive?) SuspendResult { get; set; }
        public (ResultatReactivationUtilisateur, CibleModerationUtilisateur?) ReactivateResult { get; set; }
        public DateTimeOffset? LastDateFin { get; private set; }

        public Task<PageUtilisateursAdmin> ListAsync(RechercheUtilisateursAdmin r, DateTimeOffset now, CancellationToken ct = default) =>
            Task.FromResult(new PageUtilisateursAdmin([], 0, r.Page, r.TaillePage, 1, new CompteursUtilisateursAdmin(0, 0, 0, 0)));
        public Task<UtilisateurAdminDetail?> GetDetailAsync(int id, DateTimeOffset now, CancellationToken ct = default) =>
            Task.FromResult<UtilisateurAdminDetail?>(null);
        public Task<(CibleModerationUtilisateur?, AvertissementUtilisateur?)> AvertirAsync(int id, int adminId, string msg, DateTimeOffset now, CancellationToken ct = default) =>
            Task.FromResult(AvertirResult);
        public Task<(ResultatSuspensionUtilisateur, CibleModerationUtilisateur?, SuspensionActive?)> SuspendreAsync(int id, int adminId, TypeSuspension t, string m, DateTimeOffset now, DateTimeOffset? fin, CancellationToken ct = default)
        {
            LastDateFin = fin;
            return Task.FromResult(SuspendResult);
        }
        public Task<(ResultatReactivationUtilisateur, CibleModerationUtilisateur?)> ReactiverAsync(int id, int adminId, DateTimeOffset now, CancellationToken ct = default) =>
            Task.FromResult(ReactivateResult);
    }

    private sealed class FakeListingsRepo : IModerationAnnoncesRepository
    {
        public SortieRetraitAnnonce RemoveResult { get; set; } = new(ResultatRetraitAnnonce.AnnonceIntrouvable, null, null, null, null);
        public Task<PageAnnoncesSignalees> ListAsync(RechercheAnnoncesSignalees r, CancellationToken ct = default) =>
            Task.FromResult(new PageAnnoncesSignalees([], 0, r.Page, r.TaillePage, 1, new CompteursAnnoncesSignalees(0, 0)));
        public Task<AnnonceSignaleeDetail?> GetDetailAsync(int id, CancellationToken ct = default) =>
            Task.FromResult<AnnonceSignaleeDetail?>(null);
        public Task<SortieRetraitAnnonce> RetirerAnnonceAsync(int id, int adminId, string m, DateTimeOffset now, CancellationToken ct = default) =>
            Task.FromResult(RemoveResult);
    }

    private sealed class FakeReviewsRepo : IModerationAvisRepository
    {
        public SortieSuppressionAvis DeleteResult { get; set; } = new(ResultatSuppressionAvisStatut.AvisIntrouvable, null, null, null, null, null, 0);
        public Task<PageAvisSignales> ListAsync(RechercheAvisSignales r, CancellationToken ct = default) =>
            Task.FromResult(new PageAvisSignales([], 0, r.Page, r.TaillePage, 1, new CompteursAvisSignales(0, 0)));
        public Task<AvisSignaleDetail?> GetDetailAsync(int id, CancellationToken ct = default) =>
            Task.FromResult<AvisSignaleDetail?>(null);
        public Task<SortieSuppressionAvis> SupprimerAvisAsync(int id, int adminId, string m, DateTimeOffset now, CancellationToken ct = default) =>
            Task.FromResult(DeleteResult);
    }

    private sealed class FakeVerificationSuspensionRepository : IVerificationSuspensionRepository
    {
        public SuspensionActive? ActiveByEmail { get; set; }
        public Task<SuspensionActive?> GetActiveByEmailAsync(string email, DateTimeOffset nowUtc, CancellationToken ct = default) =>
            Task.FromResult(ActiveByEmail);
        public Task<SuspensionActive?> GetActiveByIdentityUserIdAsync(string id, DateTimeOffset nowUtc, CancellationToken ct = default) =>
            Task.FromResult(ActiveByEmail);
    }

    private sealed class FakeUserRepository : IUserRepository
    {
        public bool UserExists(string email) => true;
        public Task<string?> FindUnconfirmedUserIdAsync(string email) => Task.FromResult<string?>(null);
        public Task<string> CreateUserAsync(string name, string givenName, string email, string password, string accountType, string? bceNumber = null, string language = "fr") => Task.FromResult("id");
        public Task<bool> CheckPassFor(string login, string password) => Task.FromResult(true);
        public Task<(string Prenom, string Nom)?> GetProfileNameAsync(string identityUserId, CancellationToken cancellationToken = default) => Task.FromResult<(string, string)?>(null);
        public Task<(string Email, string? PhoneNumber, string? Role, bool IsVerified)?> GetAccountInfoAsync(string userId) => Task.FromResult<(string, string?, string?, bool)?>(null);
        public Task<bool> IsEmailAvailableAsync(string userId, string email) => Task.FromResult(true);
        public Task<(string Id, string GivenName, string Name, string Email, string? PhoneNumber)> UpdateProfileAsync(string userId, string givenName, string name, string email, string? phoneNumber, string? emailChangeToken = null) =>
            Task.FromResult((userId, givenName, name, email, phoneNumber));
    }

    private sealed class FakeTokenService : ITokenService
    {
        public Task<string> GenerateTokenAsync(string login, bool remember) => Task.FromResult("jwt-token");
    }

    private sealed class FakePasswordResetRepository : IPasswordResetRepository
    {
        public Task<bool> SaveCodeAsync(string email, string code) => Task.FromResult(true);
        public Task<bool> VerifyCodeAsync(string email, string code) => Task.FromResult(true);
        public Task<PasswordResetResult> ResetPasswordAsync(string email, string code, string newPassword) => Task.FromResult(PasswordResetResult.Success);
    }

    private sealed class FakeEmailService : IEmailService
    {
        public Task SendEmailAsync(string toEmail, string subject, string htmlContent) => Task.CompletedTask;
    }
}
