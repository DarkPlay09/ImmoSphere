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

    private sealed class StubRepository : INotaryAssociationRepository
    {
        public string? Message { get; private set; }
        public int CallCount { get; private set; }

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
