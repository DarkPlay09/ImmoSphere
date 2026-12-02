using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;
using ImmoSphere.Infrastructure.Repositories;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public sealed class RendezVousServiceTest
{
    private StubRepository _repository = null!;
    private RendezVousService _service = null!;

    private static readonly DateTimeOffset Maintenant =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [TestInitialize]
    public void Initialize()
    {
        _repository = new StubRepository();

        _service = new RendezVousService(
            _repository,
            _repository,
            new FixedTimeProvider());
    }

    [TestMethod]
    public async Task ShouldReturnAvailableSlots()
    {
        var result =
            await _service.GetDisponibilitesAsync(1);

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(45, result[0].DureeMinutes);

        Assert.AreEqual(
            Maintenant,
            _repository.ReceivedInstant);
    }

    [TestMethod]
    public async Task UnpublishedPropertyShouldBeRejected()
    {
        _repository.IsPublished = false;

        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(
            () => _service.GetDisponibilitesAsync(1));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public async Task InvalidPropertyIdShouldBeRejected(int id)
    {
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(
            () => _service.GetDisponibilitesAsync(id));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(" ")]
    public void AnonymousUserShouldNotCreateAppointment(
        string identityUserId)
    {
        Assert.ThrowsExactly<UnauthorizedAccessException>(
            () => _service.CreateAsync(identityUserId, 1, 1));

        Assert.AreEqual(0, _repository.CreationCalls);
    }

    [TestMethod]
    [DataRow(0, 1)]
    [DataRow(1, 0)]
    [DataRow(-1, 1)]
    [DataRow(1, -1)]
    public void InvalidIdentifiersShouldBeRejected(
        int bienId,
        int disponibiliteId)
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => _service.CreateAsync(
                "user-1",
                bienId,
                disponibiliteId));

        Assert.AreEqual(0, _repository.CreationCalls);
    }

    [TestMethod]
    public async Task ShouldCreateAppointment()
    {
        var result = await _service.CreateAsync(
            "user-1", 5, 8);

        Assert.AreEqual(
            StatutCreationRendezVous.Cree,
            result.Statut);

        Assert.AreEqual<int?>(42, result.RendezVousId);
        Assert.AreEqual("user-1", _repository.ReceivedIdentity);
        Assert.AreEqual(5, _repository.ReceivedBienId);
        Assert.AreEqual(8, _repository.ReceivedDisponibiliteId);
    }

    [TestMethod]
    public async Task ShouldPropagateUnavailableSlot()
    {
        _repository.CreationResult = new(
            StatutCreationRendezVous.CreneauIndisponible);

        var result = await _service.CreateAsync(
            "user-1", 5, 8);

        Assert.AreEqual(
            StatutCreationRendezVous.CreneauIndisponible,
            result.Statut);
    }

    [TestMethod]
    public async Task ShouldRetrieveCurrentUserAppointments()
    {
        var result = await _service.GetMesDemandesAsync(
            "user-1");

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(42, result[0].Id);
        Assert.AreEqual(1, _repository.ReceivedUtilisateurId);
        Assert.AreEqual("mine", _repository.ReceivedAction);
    }

    [TestMethod]
    public async Task ShouldRetrieveReceivedAppointments()
    {
        var result = await _service.GetDemandesRecuesAsync(
            "user-1");

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(1, _repository.ReceivedUtilisateurId);
        Assert.AreEqual("received", _repository.ReceivedAction);
    }

    [TestMethod]
    public async Task MissingProfileShouldBeRejected()
    {
        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(
            () => _service.GetMesDemandesAsync("unknown"));

        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(
            () => _service.GetDemandesRecuesAsync("unknown"));
    }

    [TestMethod]
    public async Task ShouldAcceptAppointment()
    {
        var result = await _service.AccepterAsync(
            "user-1", 42);

        Assert.AreEqual(
            StatutTraitementRendezVous.Traite,
            result);

        Assert.AreEqual("user-1", _repository.ReceivedIdentity);
        Assert.AreEqual(42, _repository.ReceivedRendezVousId);
        Assert.IsTrue(_repository.ReceivedDecision);
    }

    [TestMethod]
    public async Task ShouldRefuseAppointment()
    {
        var result = await _service.RefuserAsync(
            "user-1", 42);

        Assert.AreEqual(
            StatutTraitementRendezVous.Traite,
            result);

        Assert.AreEqual(42, _repository.ReceivedRendezVousId);
        Assert.IsFalse(_repository.ReceivedDecision);
    }

    [TestMethod]
    public async Task ShouldPropagateForbiddenDecision()
    {
        _repository.TraitementResult =
            StatutTraitementRendezVous.Interdit;

        var result = await _service.AccepterAsync(
            "user-1", 42);

        Assert.AreEqual(
            StatutTraitementRendezVous.Interdit,
            result);
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            return Maintenant;
        }
    }

    private sealed class StubRepository :
        IDisponibiliteRepository,
        IRendezVousRepository
    {
        public Task<ResultatPropositionModification> ProposerModificationAsync(
            string identityUserId,
            int rendezVousId,
            int nouvelleDisponibiliteId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ConsultationModificationsRendezVous> ConsulterModificationsAsync(
            string identityUserId,
            int rendezVousId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<StatutTraitementModification> TraiterModificationAsync(
            string identityUserId,
            int rendezVousId,
            int modificationId,
            bool accepter,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<int>> ExpirerModificationsAsync(
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<StatutAnnulationRendezVous> AnnulerAsync(
            string identityUserId,
            int rendezVousId,
            string? motif,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public bool IsPublished { get; set; } = true;

        public int CreationCalls { get; private set; }

        public string? ReceivedIdentity { get; private set; }

        public int ReceivedBienId { get; private set; }

        public int ReceivedDisponibiliteId { get; private set; }

        public int ReceivedRendezVousId { get; private set; }

        public int ReceivedUtilisateurId { get; private set; }

        public string? ReceivedAction { get; private set; }

        public bool ReceivedDecision { get; private set; }

        public DateTimeOffset ReceivedInstant { get; private set; }

        public ResultatCreationRendezVous CreationResult
            { get; set; } = new(
                StatutCreationRendezVous.Cree, 42);

        public StatutTraitementRendezVous TraitementResult
            { get; set; } =
                StatutTraitementRendezVous.Traite;

        public Task<bool> IsPublishedBienAsync(
            int bienId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(IsPublished);
        }

        public Task<IReadOnlyList<CreneauVisite>>
            GetDisponibilitesLibresAsync(
                int bienId,
                DateTimeOffset maintenant,
                CancellationToken cancellationToken = default)
        {
            ReceivedInstant = maintenant;

            return Task.FromResult<IReadOnlyList<CreneauVisite>>(
            [
                new CreneauVisite(
                    8,
                    new DateOnly(2026, 12, 4),
                    new TimeOnly(14, 0),
                    45)
            ]);
        }

        public Task<ResultatCreationRendezVous> CreateAsync(
            string identityUserId,
            int bienId,
            int disponibiliteId,
            CancellationToken cancellationToken = default)
        {
            CreationCalls++;

            ReceivedIdentity = identityUserId;
            ReceivedBienId = bienId;
            ReceivedDisponibiliteId = disponibiliteId;

            return Task.FromResult(CreationResult);
        }

        public Task<int?> FindUtilisateurIdAsync(
            string identityUserId,
            CancellationToken cancellationToken = default)
        {
            int? id = identityUserId == "user-1"
                ? 1
                : null;

            return Task.FromResult(id);
        }

        public Task<IReadOnlyList<RendezVousResume>>
            GetMesDemandesAsync(
                int utilisateurId,
                CancellationToken cancellationToken = default)
        {
            ReceivedUtilisateurId = utilisateurId;
            ReceivedAction = "mine";

            return GetAppointments();
        }

        public Task<IReadOnlyList<RendezVousResume>>
            GetDemandesRecuesAsync(
                int utilisateurId,
                CancellationToken cancellationToken = default)
        {
            ReceivedUtilisateurId = utilisateurId;
            ReceivedAction = "received";

            return GetAppointments();
        }

        public Task<StatutTraitementRendezVous> TraiterAsync(
            string identityUserId,
            int rendezVousId,
            bool accepter,
            CancellationToken cancellationToken = default)
        {
            ReceivedIdentity = identityUserId;
            ReceivedRendezVousId = rendezVousId;
            ReceivedDecision = accepter;

            return Task.FromResult(TraitementResult);
        }

        private static Task<IReadOnlyList<RendezVousResume>>
            GetAppointments()
        {
            return Task.FromResult<IReadOnlyList<RendezVousResume>>(
            [
                new RendezVousResume(
                    42,
                    5,
                    "Maison de test",
                    8,
                    new DateTime(
                        2026, 12, 4, 13, 0, 0,
                        DateTimeKind.Utc),
                    45,
                    StatutsRendezVous.Propose,
                    "Emma",
                    "Dubois")
            ]);
        }
    }
}