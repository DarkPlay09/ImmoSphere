using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public sealed class NotaryAssociationServiceTest
{
    [TestMethod]
    public async Task ValidRequestTrimsMessageAndNotaryId()
    {
        var repository = new StubRepository();
        var receipt = await new NotaryAssociationService(repository)
            .CreateAsync("client", " notary ", 18, " Bonjour ");
        Assert.AreEqual("notary", receipt.NotaryId);
        Assert.AreEqual("Bonjour", repository.Message);
        Assert.AreEqual(1, repository.CallCount);
    }

    [TestMethod]
    public async Task BlankMessageIsStoredAsNull()
    {
        var repository = new StubRepository();
        await new NotaryAssociationService(repository).CreateAsync("client", "notary", 18, "  ");
        Assert.IsNull(repository.Message);
    }

    [TestMethod]
    [DataRow("", 18)]
    [DataRow("notary", 0)]
    [DataRow("client", 18)]
    public async Task InvalidIdentifiersAreRejectedBeforeRepository(string notaryId, int bienId)
    {
        var repository = new StubRepository();
        await Assert.ThrowsExactlyAsync<ArgumentException>(() =>
            new NotaryAssociationService(repository).CreateAsync("client", notaryId, bienId, null));
        Assert.AreEqual(0, repository.CallCount);
    }

    [TestMethod]
    public async Task InvalidMessagesAndMissingSessionAreRejected()
    {
        var repository = new StubRepository();
        var service = new NotaryAssociationService(repository);
        await Assert.ThrowsExactlyAsync<ArgumentException>(() =>
            service.CreateAsync("client", "notary", 18, new string('a', 1001)));
        await Assert.ThrowsExactlyAsync<ArgumentException>(() =>
            service.CreateAsync("client", "notary", 18, "a\0b"));
        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() =>
            service.CreateAsync("", "notary", 18, null));
        Assert.AreEqual(0, repository.CallCount);
    }

    [TestMethod]
    public async Task ReceivedRequestsReturnsAllStatusesAndCountsOnlyExpectedStatuses()
    {
        var repository = new StubRepository
        {
            Requests = new[] { Summary("pending"), Summary("accepted"), Summary("pending"),
                Summary("refused"), Summary("expired"), Summary("replaced") }
        };
        var result = await new NotaryAssociationService(repository).GetReceivedRequestsAsync("notary");

        Assert.AreEqual("notary", repository.UserId);
        Assert.AreEqual(1, repository.CallCount);
        Assert.AreEqual(new NotaryAssociationRequestCounts(2, 1, 1), result.Counts);
        CollectionAssert.AreEqual(repository.Requests.ToArray(), result.Requests.ToArray());
    }

    [TestMethod]
    public async Task ReceivedRequestsReturnsZeroCountsForEmptyList()
    {
        var result = await new NotaryAssociationService(new StubRepository())
            .GetReceivedRequestsAsync("notary");
        Assert.AreEqual(new NotaryAssociationRequestCounts(0, 0, 0), result.Counts);
        Assert.AreEqual(0, result.Requests.Count);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public async Task ReceivedRequestsRejectsMissingSession(string identityUserId)
    {
        var repository = new StubRepository();
        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() =>
            new NotaryAssociationService(repository).GetReceivedRequestsAsync(identityUserId));
        Assert.AreEqual(0, repository.CallCount);
    }

    [TestMethod]
    [DataRow("accept", NotaryAssociationStatuses.Accepted)]
    [DataRow("refuse", NotaryAssociationStatuses.Refused)]
    public async Task DecisionUpdatesExpectedStatusAndReturnsCounts(string action, int statusId)
    {
        var repository = new StubRepository();
        var requestId = Guid.NewGuid();
        var result = await new NotaryAssociationService(repository).UpdateStatusAsync("notary", requestId, action);
        Assert.AreEqual(statusId, repository.StatusId);
        Assert.AreEqual(requestId, repository.RequestId);
        Assert.AreEqual("notary", repository.UserId);
        Assert.AreEqual(2, repository.CallCount);
        Assert.AreEqual(0, result.Counts.Pending);
    }

    [TestMethod]
    [DataRow("pending")]
    [DataRow("expired")]
    [DataRow("")]
    public async Task DecisionRejectsInvalidAction(string action)
    {
        var repository = new StubRepository();
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => new NotaryAssociationService(repository)
            .UpdateStatusAsync("notary", Guid.NewGuid(), action));
        Assert.AreEqual(0, repository.CallCount);
    }

    [TestMethod]
    public async Task DetailAndDecisionRejectMissingSessionOrInvalidId()
    {
        var repository = new StubRepository();
        var service = new NotaryAssociationService(repository);
        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => service.GetRequestDetailAsync("", Guid.NewGuid()));
        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => service.UpdateStatusAsync("", Guid.NewGuid(), "accept"));
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => service.GetRequestDetailAsync("notary", Guid.Empty));
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => service.UpdateStatusAsync("notary", Guid.Empty, "accept"));
        Assert.AreEqual(0, repository.CallCount);
    }

    private static NotaryAssociationRequestSummary Summary(string status) => new(
        Guid.NewGuid(), "reference", status, "purchase", new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc),
        new NotaryAssociationClient("client", "Loick", "Carlier", null),
        new NotaryAssociationProperty("18", "Maison", "Liège", "4000", null, null, 285000m, "18", "B"));

    private sealed class StubRepository : INotaryAssociationRepository
    {
        public int StatusId { get; private set; }
        public Guid RequestId { get; private set; }
        public string? Message { get; private set; }
        public int CallCount { get; private set; }
        public string? UserId { get; private set; }
        public IReadOnlyList<NotaryAssociationRequestSummary> Requests { get; init; } = [];

        public Task<IReadOnlyList<NotaryAssociationRequestSummary>> GetReceivedRequestsAsync(string identityUserId)
        {
            CallCount++;
            UserId = identityUserId;
            return Task.FromResult(Requests);
        }

        public Task<NotaryAssociationRequestDetail> GetRequestDetailAsync(string identityUserId, Guid requestId)
            => throw new NotImplementedException();

        public Task UpdateStatusAsync(string identityUserId, Guid requestId, int statusId)
        {
            CallCount++;
            UserId = identityUserId;
            RequestId = requestId;
            StatusId = statusId;
            return Task.CompletedTask;
        }

        public Task<NotaryAssociationReceipt> CreateAsync(string identityUserId, string notaryId,
            int bienId, string? message)
        {
            CallCount++;
            Message = message;
            return Task.FromResult(new NotaryAssociationReceipt(Guid.NewGuid(), notaryId,
                bienId.ToString(), "Claire Dubois", null, "Maison", null, DateTime.UtcNow, "pending"));
        }
    }
}
