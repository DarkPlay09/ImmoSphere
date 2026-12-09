using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Domain.Tests.Services;

/// <summary>Règles métier de la gestion des administrateurs (UC35, règles 5 et 6).</summary>
[TestClass]
public sealed class AdministrateurServiceTest
{
    private const string AdminId = "identity-admin";
    private const string NonAdminId = "identity-client";
    private static readonly DateTimeOffset Maintenant = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    private FakeAdminAccesService _acces = null!;
    private FakeAdministrateurRepository _repo = null!;
    private FakeNotificationAdmin _notifications = null!;
    private AdministrateurService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _acces = new FakeAdminAccesService(AdminId);
        _repo = new FakeAdministrateurRepository();
        _notifications = new FakeNotificationAdmin();
        _service = new AdministrateurService(_acces, _repo, _notifications, new FixedTimeProvider(Maintenant));
    }

    [TestMethod]
    public async Task NonAdminShouldBeRejectedOnAllOperations()
    {
        await Assert.ThrowsExactlyAsync<AdminRequiredException>(
            () => _service.ListAsync(NonAdminId, null, 1, 20, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<AdminRequiredException>(
            () => _service.SearchCandidatsAsync(NonAdminId, "camille", 10, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<AdminRequiredException>(
            () => _service.AttribuerDroitsAsync(NonAdminId, 5, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<AdminRequiredException>(
            () => _service.RetirerDroitsAsync(NonAdminId, 5, CancellationToken.None));
    }

    [TestMethod]
    public async Task ListShouldValidatePaginationAndSearchLength()
    {
        var exPage = await Assert.ThrowsExactlyAsync<RechercheAdminInvalideException>(
            () => _service.ListAsync(AdminId, null, 0, 20, CancellationToken.None));
        Assert.AreEqual(RegleRechercheAdmin.PageInvalide, exPage.Regle);

        var exSize = await Assert.ThrowsExactlyAsync<RechercheAdminInvalideException>(
            () => _service.ListAsync(AdminId, null, 1, 101, CancellationToken.None));
        Assert.AreEqual(RegleRechercheAdmin.TaillePageInvalide, exSize.Regle);

        var exLong = await Assert.ThrowsExactlyAsync<RechercheAdminInvalideException>(
            () => _service.ListAsync(AdminId, new string('a', 101), 1, 20, CancellationToken.None));
        Assert.AreEqual(RegleRechercheAdmin.TexteTropLong, exLong.Regle);
    }

    [TestMethod]
    public async Task SearchCandidatsShouldReturnEmptyForShortQueries()
    {
        var resultat = await _service.SearchCandidatsAsync(AdminId, "a", 10, CancellationToken.None);

        Assert.AreEqual(0, resultat.Count);
        Assert.IsNull(_repo.DernierTexteCandidat);
    }

    [TestMethod]
    public async Task GrantShouldAssignRoleAndSendEmail()
    {
        var compte = new AdministrateurCompte(5, "id-5", "Emma", "Dubois", "emma@example.test", Maintenant, StatutAdministrateur.Actif);
        _repo.ResultatAttribution = (ResultatAttributionAdmin.Attribue, compte);

        var result = await _service.AttribuerDroitsAsync(AdminId, 5, CancellationToken.None);

        Assert.AreEqual(5, result.Id);
        Assert.AreEqual(Maintenant, _repo.DerniereDateAttribution);
        Assert.AreEqual("emma@example.test", _notifications.DernierEmailAttribution);
    }

    [TestMethod]
    public async Task GrantShouldRejectProfessionalRoleWithConflict()
    {
        _repo.ResultatAttribution = (ResultatAttributionAdmin.RoleProfessionnelExistant, null);

        var ex = await Assert.ThrowsExactlyAsync<ConflitAdminException>(
            () => _service.AttribuerDroitsAsync(AdminId, 5, CancellationToken.None));

        Assert.AreEqual(ConflitAdmin.RoleProfessionnelExistant, ex.Conflit);
        Assert.IsNull(_notifications.DernierEmailAttribution);
    }

    [TestMethod]
    public async Task GrantShouldRejectAlreadyAdminAndUnknownUser()
    {
        _repo.ResultatAttribution = (ResultatAttributionAdmin.DejaAdministrateur, null);
        var ex = await Assert.ThrowsExactlyAsync<ConflitAdminException>(
            () => _service.AttribuerDroitsAsync(AdminId, 5, CancellationToken.None));
        Assert.AreEqual(ConflitAdmin.DejaAdministrateur, ex.Conflit);

        _repo.ResultatAttribution = (ResultatAttributionAdmin.UtilisateurIntrouvable, null);
        await Assert.ThrowsExactlyAsync<AdminUserNotFoundException>(
            () => _service.AttribuerDroitsAsync(AdminId, 999, CancellationToken.None));
    }

    [TestMethod]
    public async Task RevokeShouldSucceedAndNotifyUser()
    {
        var compte = new AdministrateurCompte(6, "id-6", "Thomas", "Lambert", "thomas@example.test", null, StatutAdministrateur.Actif);
        _repo.ResultatRetrait = (ResultatRetraitAdmin.Retire, compte);

        await _service.RetirerDroitsAsync(AdminId, 6, CancellationToken.None);

        Assert.AreEqual("thomas@example.test", _notifications.DernierEmailRetrait);
    }

    [TestMethod]
    public async Task RevokeShouldRejectLastAdminAndAlreadyRevoked()
    {
        _repo.ResultatRetrait = (ResultatRetraitAdmin.DernierAdministrateur, null);
        var exLast = await Assert.ThrowsExactlyAsync<ConflitAdminException>(
            () => _service.RetirerDroitsAsync(AdminId, 1, CancellationToken.None));
        Assert.AreEqual(ConflitAdmin.DernierAdministrateur, exLast.Conflit);

        _repo.ResultatRetrait = (ResultatRetraitAdmin.NonAdministrateur, null);
        var exRevoked = await Assert.ThrowsExactlyAsync<ConflitAdminException>(
            () => _service.RetirerDroitsAsync(AdminId, 2, CancellationToken.None));
        Assert.AreEqual(ConflitAdmin.DejaRetire, exRevoked.Conflit);
    }

    [TestMethod]
    public async Task NotificationAdminServiceShouldSwallowEmailErrors()
    {
        var emailStub = new ThrowingEmailService();
        var notifier = new NotificationAdminService(emailStub, NullLogger<NotificationAdminService>.Instance);

        await notifier.NotifierAttributionAsync("a@example.test", "Alice");
        await notifier.NotifierRetraitAsync("a@example.test", "Alice");

        Assert.AreEqual(2, emailStub.Calls);
    }

    private sealed class FakeAdminAccesService(string allowedId) : IAdminAccesService
    {
        public Task<AccesAdministrateur> ExigerAccesAsync(string identityUserId, CancellationToken cancellationToken) =>
            identityUserId == allowedId
                ? Task.FromResult(new AccesAdministrateur(1, allowedId, "Alex", "Admin", "admin@example.test"))
                : throw new AdminRequiredException();
    }

    private sealed class FakeAdministrateurRepository : IAdministrateurRepository
    {
        public string? DernierTexteCandidat { get; private set; }
        public DateTimeOffset? DerniereDateAttribution { get; private set; }
        public (ResultatAttributionAdmin, AdministrateurCompte?) ResultatAttribution { get; set; }
        public (ResultatRetraitAdmin, AdministrateurCompte?) ResultatRetrait { get; set; }

        public Task<PageAdministrateurs> ListAsync(
            RechercheAdministrateurs recherche,
            string currentIdentityUserId,
            CancellationToken cancellationToken) =>
            Task.FromResult(new PageAdministrateurs([], 0, recherche.Page, recherche.TaillePage, 1));

        public Task<IReadOnlyList<CandidatAdministrateur>> SearchCandidatsAsync(
            string texte,
            int limite,
            CancellationToken cancellationToken)
        {
            DernierTexteCandidat = texte;
            return Task.FromResult<IReadOnlyList<CandidatAdministrateur>>([]);
        }

        public Task<(ResultatAttributionAdmin Resultat, AdministrateurCompte? Compte)> AttribuerDroitsAsync(
            int utilisateurId,
            DateTimeOffset dateAttribution,
            CancellationToken cancellationToken)
        {
            DerniereDateAttribution = dateAttribution;
            return Task.FromResult(ResultatAttribution);
        }

        public Task<(ResultatRetraitAdmin Resultat, AdministrateurCompte? Compte)> RetirerDroitsAsync(
            int utilisateurId,
            CancellationToken cancellationToken) =>
            Task.FromResult(ResultatRetrait);
    }

    private sealed class FakeNotificationAdmin : INotificationAdminService
    {
        public string? DernierEmailAttribution { get; private set; }
        public string? DernierEmailRetrait { get; private set; }

        public Task NotifierAttributionAsync(string email, string prenom)
        {
            DernierEmailAttribution = email;
            return Task.CompletedTask;
        }

        public Task NotifierRetraitAsync(string email, string prenom)
        {
            DernierEmailRetrait = email;
            return Task.CompletedTask;
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class ThrowingEmailService : IEmailService
    {
        public int Calls { get; private set; }

        public Task SendEmailAsync(string toEmail, string subject, string htmlContent)
        {
            Calls++;
            throw new InvalidOperationException("SMTP indisponible");
        }
    }
}
