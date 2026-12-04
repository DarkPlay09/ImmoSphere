using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Exceptions.Notaries;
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

    [TestMethod]
    [DataRow("  Claire Dubois  ", "  Liège  ", "  Liège  ", "Claire Dubois", "Liège", "Liège")]
    [DataRow(null, "  ", "", null, null, null)]
    [DataRow("Dubois", null, "Namur", "Dubois", null, "Namur")]
    public async Task SearchNormalizesFiltersAndForwardsToken(string? name, string? city,
        string? province, string? expectedName, string? expectedCity, string? expectedProvince)
    {
        IReadOnlyList<Notary> expected = [new Notary { Id = "notary-1" }];
        var repository = new StubRepository(expected);
        using var cts = new CancellationTokenSource();

        var result = await new NotariesService(repository)
            .SearchNotariesAsync(name, city, province, cts.Token);

        Assert.AreSame(expected, result);
        Assert.AreEqual(expectedName, repository.ReceivedName);
        Assert.AreEqual(expectedCity, repository.ReceivedCity);
        Assert.AreEqual(expectedProvince, repository.ReceivedProvince);
        Assert.AreEqual(cts.Token, repository.ReceivedToken);
        Assert.AreEqual(1, repository.CallCount);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    public async Task SearchRejectsTooLongCriterionBeforeCallingRepository(int index)
    {
        var filters = new string?[3];
        filters[index] = new string('a', 101);
        var repository = new StubRepository([]);

        var error = await Assert.ThrowsExactlyAsync<RechercheTropLongueException>(() =>
            new NotariesService(repository).SearchNotariesAsync(filters[0], filters[1], filters[2]));

        Assert.AreEqual(100, error.LongueurMax);
        Assert.AreEqual(0, repository.CallCount);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    public async Task SearchRejectsNullCharacterBeforeCallingRepository(int index)
    {
        var filters = new string?[3];
        filters[index] = "Dub\0ois";
        var repository = new StubRepository([]);

        await Assert.ThrowsExactlyAsync<InvalidNotarySearchException>(() =>
            new NotariesService(repository).SearchNotariesAsync(filters[0], filters[1], filters[2]));

        Assert.AreEqual(0, repository.CallCount);
    }

    [TestMethod]
    public async Task SearchAcceptsExactly100CharactersAfterTrimmingAndReturnsEmptyList()
    {
        var repository = new StubRepository([]);
        var term = new string('a', 100);
        var result = await new NotariesService(repository).SearchNotariesAsync(" " + term + " ", term, term);

        Assert.AreEqual(0, result.Count);
        Assert.AreEqual(term, repository.ReceivedName);
        Assert.AreEqual(term, repository.ReceivedCity);
        Assert.AreEqual(term, repository.ReceivedProvince);
        Assert.AreEqual(1, repository.CallCount);
    }

    [TestMethod]
    public async Task SearchPropagatesRepositoryFailure()
    {
        var failure = new InvalidOperationException("Database unavailable");
        var repository = new StubRepository([], failure);
        var error = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
            new NotariesService(repository).SearchNotariesAsync("Dubois", null, null));
        Assert.AreSame(failure, error);
    }

    [TestMethod]
    public async Task SearchPropagatesTimeout()
    {
        var failure = new TimeoutException("Database timeout");
        var repository = new StubRepository([], failure);
        var error = await Assert.ThrowsExactlyAsync<TimeoutException>(() =>
            new NotariesService(repository).SearchNotariesAsync(null, "Liège", null));
        Assert.AreSame(failure, error);
    }

    [TestMethod]
    public async Task SearchPropagatesCancellation()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var repository = new StubRepository([], new OperationCanceledException(cts.Token));
        var error = await Assert.ThrowsExactlyAsync<OperationCanceledException>(() =>
            new NotariesService(repository).SearchNotariesAsync(null, null, "Namur", cts.Token));
        Assert.AreEqual(cts.Token, error.CancellationToken);
        Assert.AreEqual(cts.Token, repository.ReceivedToken);
    }

    private sealed class StubRepository(IReadOnlyList<Notary> notaries, Exception? exception = null)
        : INotariesRepository
    {
        public CancellationToken ReceivedToken { get; private set; }
        public int CallCount { get; private set; }

        public string? ReceivedName { get; private set; }
        public string? ReceivedCity { get; private set; }
        public string? ReceivedProvince { get; private set; }

        public Task<IReadOnlyList<Notary>> SearchNotariesAsync(string? name, string? city,
            string? province, CancellationToken cancellationToken = default)
        {
            ReceivedName = name;
            ReceivedCity = city;
            ReceivedProvince = province;
            return GetAllNotariesAsync(cancellationToken);
        }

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
