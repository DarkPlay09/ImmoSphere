using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace ImmoSphere.Domain.Tests.Services;

/// <summary>Règles métier de la vue « Toutes les annonces » et de la suppression sans signalement (KAN-450).</summary>
[TestClass]
public sealed class AnnoncesAdminServiceTest
{
    private const string AdminIdentity = "id-admin";
    private const string AgentIdentity = "id-agent";
    private const string ClientIdentity = "id-client";
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 20, 11, 0, 0, TimeSpan.Zero);

    private StubAdminAccesService _acces = null!;
    private FakeAnnoncesAdminRepo _repo = null!;
    private FakeModerationAnnoncesRepo _moderationRepo = null!;
    private FakeNotificationModeration _notifs = null!;
    private ModerationAnnoncesService _moderationService = null!;
    private CapturingLogger<AnnoncesAdminService> _logger = null!;
    private AnnoncesAdminService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _acces = new StubAdminAccesService(AdminIdentity);
        _repo = new FakeAnnoncesAdminRepo();
        _moderationRepo = new FakeModerationAnnoncesRepo();
        _notifs = new FakeNotificationModeration();
        _moderationService = new ModerationAnnoncesService(_acces, _moderationRepo, _notifs, new FixedTimeProvider(NowUtc));
        _logger = new CapturingLogger<AnnoncesAdminService>();
        _service = new AnnoncesAdminService(_acces, _repo, _moderationService, _logger);
    }

    [TestMethod]
    public async Task NonAdminAndAgentShouldBeRejectedOnListAndDelete()
    {
        var filtres = new FiltresAnnoncesAdmin(null, null, null, null, 1, 10);

        await Assert.ThrowsExactlyAsync<AdminRequiredException>(() => _service.ListAsync(ClientIdentity, filtres));
        await Assert.ThrowsExactlyAsync<AdminRequiredException>(() => _service.ListAsync(AgentIdentity, filtres));
        await Assert.ThrowsExactlyAsync<AdminRequiredException>(() => _service.SupprimerAnnonceAsync(ClientIdentity, 10, null));
        await Assert.ThrowsExactlyAsync<AdminRequiredException>(() => _service.SupprimerAnnonceAsync(AgentIdentity, 10, null));
    }

    [TestMethod]
    public async Task InvalidFiltersShouldBeRejectedWithStableValidationException()
    {
        await Assert.ThrowsExactlyAsync<ModerationValidationException>(() =>
            _service.ListAsync(AdminIdentity, new FiltresAnnoncesAdmin(null, "inconnu", null, null, 1, 10)));
        await Assert.ThrowsExactlyAsync<ModerationValidationException>(() =>
            _service.ListAsync(AdminIdentity, new FiltresAnnoncesAdmin(null, null, null, "invalide", 1, 10)));
        await Assert.ThrowsExactlyAsync<ModerationValidationException>(() =>
            _service.ListAsync(AdminIdentity, new FiltresAnnoncesAdmin(null, null, 0, null, 1, 10)));
        await Assert.ThrowsExactlyAsync<RechercheAdminInvalideException>(() =>
            _service.ListAsync(AdminIdentity, new FiltresAnnoncesAdmin(null, null, null, null, 0, 10)));
    }

    [TestMethod]
    public async Task DeleteWithoutReportShouldReuseModerationNotifyAndWriteStructuredLogTrace()
    {
        _moderationRepo.RemoveResult = new SortieRetraitAnnonce(
            ResultatRetraitAnnonce.Retiree,
            new DecisionModeration(ReglesAnnoncesAdmin.MotifSuppressionDirecte, NowUtc),
            "Appartement Liège",
            "agent@agence.test",
            "Claire",
            AgenceId: 7);

        var decision = await _service.SupprimerAnnonceAsync(AdminIdentity, 42, null);

        Assert.AreEqual(ReglesAnnoncesAdmin.MotifSuppressionDirecte, decision.Motif);
        Assert.AreEqual(ReglesAnnoncesAdmin.MotifSuppressionDirecte, _moderationRepo.LastMotif);
        Assert.AreEqual("agent@agence.test", _notifs.LastEmail);
        Assert.AreEqual(1, _logger.Entries.Count);
        var properties = _logger.Entries[0];
        Assert.AreEqual(42, properties["BienId"]);
        Assert.AreEqual(99, properties["AdminId"]);
        Assert.AreEqual(7, properties["AgenceId"]);
        Assert.AreEqual(NowUtc, properties["DateTraitementUtc"]);
    }

    [TestMethod]
    public async Task DeletingMissingOrAlreadyRemovedListingShouldThrowNotFound()
    {
        _moderationRepo.RemoveResult = new SortieRetraitAnnonce(
            ResultatRetraitAnnonce.AnnonceIntrouvable, null, null, null, null);
        await Assert.ThrowsExactlyAsync<ModerationNotFoundException>(
            () => _service.SupprimerAnnonceAsync(AdminIdentity, 42, "Motif"));

        _moderationRepo.RemoveResult = new SortieRetraitAnnonce(
            ResultatRetraitAnnonce.DejaRetiree, new DecisionModeration("Déjà retirée", NowUtc), "Titre", null, null);
        await Assert.ThrowsExactlyAsync<ModerationNotFoundException>(
            () => _service.SupprimerAnnonceAsync(AdminIdentity, 42, "Motif"));

        Assert.AreEqual(0, _logger.Entries.Count);
    }

    private sealed class StubAdminAccesService(string allowedId) : IAdminAccesService
    {
        public Task<AccesAdministrateur> ExigerAccesAsync(string id, CancellationToken ct = default) =>
            id == allowedId
                ? Task.FromResult(new AccesAdministrateur(99, id, "Admin", "Test", "admin@test"))
                : throw new AdminRequiredException();
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeAnnoncesAdminRepo : IAnnoncesAdminRepository
    {
        public Task<PageAnnoncesAdmin> ListAsync(RechercheAnnoncesAdmin r, CancellationToken ct = default) =>
            Task.FromResult(new PageAnnoncesAdmin([], 0, r.Page, r.TaillePage, 1, []));
    }

    private sealed class FakeModerationAnnoncesRepo : IModerationAnnoncesRepository
    {
        public string? LastMotif { get; private set; }
        public SortieRetraitAnnonce RemoveResult { get; set; } =
            new(ResultatRetraitAnnonce.AnnonceIntrouvable, null, null, null, null);

        public Task<PageAnnoncesSignalees> ListAsync(RechercheAnnoncesSignalees r, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<AnnonceSignaleeDetail?> GetDetailAsync(int id, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<SortieRetraitAnnonce> RetirerAnnonceAsync(
            int bienId, int adminId, string motif, DateTimeOffset nowUtc, CancellationToken ct = default)
        {
            LastMotif = motif;
            return Task.FromResult(RemoveResult);
        }
    }

    private sealed class FakeNotificationModeration : INotificationModerationService
    {
        public string? LastEmail { get; private set; }
        public Task NotifierAvertissementAsync(string email, string prenom, string message) => Task.CompletedTask;
        public Task NotifierSuspensionAsync(string email, string prenom, TypeSuspension type, DateTimeOffset? dateFinUtc, string motif) => Task.CompletedTask;
        public Task NotifierReactivationAsync(string email, string prenom) => Task.CompletedTask;
        public Task NotifierRetraitAnnonceAsync(string email, string prenom, string titreAnnonce, string motif)
        {
            LastEmail = email;
            return Task.CompletedTask;
        }
        public Task NotifierSuppressionAvisAsync(string email, string prenom, string profilEvalueNom, string motif) => Task.CompletedTask;
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<Dictionary<string, object?>> Entries { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (state is IEnumerable<KeyValuePair<string, object?>> pairs)
            {
                Entries.Add(pairs.ToDictionary(p => p.Key, p => p.Value));
            }
        }
    }
}
