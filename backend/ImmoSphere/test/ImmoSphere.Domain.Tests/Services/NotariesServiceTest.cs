using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public sealed class NotariesServiceTest
{
    [TestMethod]
    public async Task GetAllReturnsRepositoryResultAndForwardsToken()
    {
        IReadOnlyList<Notary> expected = [new Notary
        {
            Id = "notary-1", FullName = "Claire Dubois", Province = "Liège",
            Languages = ["FR", "NL"], Email = "claire@example.test",
            Street = "Rue de la Station", Number = "12A", Box = "3",
            PostalCode = "4000", City = "Liège", Description = "Étude notariale de démonstration."
        }];
        var repository = new StubRepository(expected);
        using var cts = new CancellationTokenSource();

        var result = await new NotariesService(repository).GetAllNotariesAsync(cts.Token);

        Assert.AreSame(expected, result);
        Assert.AreEqual(cts.Token, repository.ReceivedToken);
        Assert.AreEqual(1, repository.CallCount);
    }

    [TestMethod]
    public async Task GetAllReturnsEmptyListWhenRepositoryIsEmpty()
    {
        var repository = new StubRepository([]);

        var result = await new NotariesService(repository).GetAllNotariesAsync();

        Assert.AreEqual(0, result.Count);
        Assert.AreEqual(1, repository.CallCount);
    }

    [TestMethod]
    public async Task GetAllPropagatesRepositoryFailure()
    {
        var failure = new InvalidOperationException("Database unavailable");
        var repository = new StubRepository([], failure);

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => new NotariesService(repository).GetAllNotariesAsync());

        Assert.AreSame(failure, exception);
        Assert.AreEqual(1, repository.CallCount);
    }

    [TestMethod]
    public async Task GetAllPropagatesRepositoryTimeout()
    {
        var failure = new TimeoutException("Database timeout");
        var repository = new StubRepository([], failure);

        var exception = await Assert.ThrowsExactlyAsync<TimeoutException>(
            () => new NotariesService(repository).GetAllNotariesAsync());

        Assert.AreSame(failure, exception);
    }

    [TestMethod]
    public async Task GetAllPropagatesCancellation()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var repository = new StubRepository([], new OperationCanceledException(cts.Token));

        var exception = await Assert.ThrowsExactlyAsync<OperationCanceledException>(
            () => new NotariesService(repository).GetAllNotariesAsync(cts.Token));

        Assert.AreEqual(cts.Token, exception.CancellationToken);
        Assert.AreEqual(cts.Token, repository.ReceivedToken);
        Assert.AreEqual(1, repository.CallCount);
    }

    private sealed class StubRepository(IReadOnlyList<Notary> notaries, Exception? exception = null)
        : INotariesRepository
    {
        public CancellationToken ReceivedToken { get; private set; }
        public int CallCount { get; private set; }

        public Task<IReadOnlyList<Notary>> GetAllNotariesAsync(CancellationToken cancellationToken = default)
        {
            ReceivedToken = cancellationToken;
            CallCount++;
            return exception is null
                ? Task.FromResult(notaries)
                : Task.FromException<IReadOnlyList<Notary>>(exception);
        }
    }
}
