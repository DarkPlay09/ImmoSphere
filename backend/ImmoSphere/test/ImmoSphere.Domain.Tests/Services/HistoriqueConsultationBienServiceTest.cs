
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public sealed class HistoriqueConsultationBienServiceTest
{
    private StubRepository _repository = null!;

    private HistoriqueConsultationBienService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _repository = new StubRepository();

        _service = new HistoriqueConsultationBienService(
            _repository);
    }

    [TestMethod]
    public async Task ShouldRecordConsultation()
    {
        await _service.RecordAsync("user-1", 5);

        Assert.AreEqual(1, _repository.LastUtilisateurId);
        Assert.AreEqual(5, _repository.LastBienId);
    }

    [TestMethod]
    public async Task ShouldApplyMaximumHistorySize()
    {
        await _service.RecordAsync("user-1", 5);

        Assert.AreEqual(10, _repository.LastMaxCount);
    }

    [TestMethod]
    public async Task ShouldReturnRecentConsultations()
    {
        var consultation = new ConsultationBien(
            5,
            new DateTime(
                2026, 12, 16, 10, 0, 0,
                DateTimeKind.Utc));

        _repository.Consultations = [consultation];

        var result = await _service.GetRecentAsync("user-1");

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(consultation, result[0]);
        Assert.AreEqual(1, _repository.LastUtilisateurId);
        Assert.AreEqual(10, _repository.LastMaxCount);
    }

    [TestMethod]
    public async Task ShouldReturnEmptyHistory()
    {
        var result = await _service.GetRecentAsync("user-1");

        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public async Task ShouldRejectUnavailableProperty()
    {
        _repository.CanRecord = false;

        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(
            () => _service.RecordAsync("user-1", 5));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public async Task ShouldRejectInvalidPropertyId(int bienId)
    {
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(
            () => _service.RecordAsync("user-1", bienId));

        Assert.AreEqual(0, _repository.RecordCalls);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(" ")]
    [DataRow("unknown-user")]
    public async Task ShouldRejectUnknownUser(string userId)
    {
        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(
            () => _service.GetRecentAsync(userId));

        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(
            () => _service.RecordAsync(userId, 5));

        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(
            () => _service.ClearAsync(userId));

        Assert.AreEqual(0, _repository.RecordCalls);
        Assert.AreEqual(0, _repository.ClearCalls);
    }

    [TestMethod]
    public async Task ShouldClearCurrentUserHistory()
    {
        await _service.ClearAsync("user-1");

        Assert.AreEqual(1, _repository.ClearCalls);
        Assert.AreEqual(1, _repository.LastUtilisateurId);
    }

    [TestMethod]
    public async Task ShouldResolveDifferentUsers()
    {
        await _service.RecordAsync("user-1", 5);

        Assert.AreEqual(1, _repository.LastUtilisateurId);

        await _service.RecordAsync("user-2", 5);

        Assert.AreEqual(2, _repository.LastUtilisateurId);
    }

    private sealed class StubRepository
        : IHistoriqueConsultationBienRepository
    {
        public IReadOnlyList<ConsultationBien>
            Consultations { get; set; } = [];

        public bool CanRecord { get; set; } = true;

        public int LastUtilisateurId { get; private set; }

        public int LastBienId { get; private set; }

        public int LastMaxCount { get; private set; }

        public int RecordCalls { get; private set; }

        public int ClearCalls { get; private set; }

        public Task<int?> FindUtilisateurIdAsync(
            string identityUserId,
            CancellationToken cancellationToken = default)
        {
            int? id = identityUserId switch
            {
                "user-1" => 1,
                "user-2" => 2,
                _ => null
            };

            return Task.FromResult(id);
        }

        public Task<IReadOnlyList<ConsultationBien>> GetRecentAsync(
            int utilisateurId,
            int maxCount,
            CancellationToken cancellationToken = default)
        {
            LastUtilisateurId = utilisateurId;
            LastMaxCount = maxCount;

            return Task.FromResult(Consultations);
        }

        public Task<bool> RecordAsync(
            int utilisateurId,
            int bienId,
            int maxCount,
            CancellationToken cancellationToken = default)
        {
            RecordCalls++;

            LastUtilisateurId = utilisateurId;
            LastBienId = bienId;
            LastMaxCount = maxCount;

            return Task.FromResult(CanRecord);
        }

        public Task ClearAsync(
            int utilisateurId,
            CancellationToken cancellationToken = default)
        {
            ClearCalls++;
            LastUtilisateurId = utilisateurId;

            return Task.CompletedTask;
        }
    }
}
