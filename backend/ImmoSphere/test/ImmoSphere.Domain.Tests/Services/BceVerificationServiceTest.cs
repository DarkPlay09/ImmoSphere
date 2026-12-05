using ImmoSphere.Domain.Exceptions.Auth;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Auth;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public class BceVerificationServiceTest
{
    // Numéro fictif pour les tests : seule la clé de contrôle est valide.
    private const string Number = "0999999922";

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("123")]
    [DataRow("0999999923")]
    [DataRow("ABCDEFGHIJ")]
    public async Task InvalidNumberIsRejectedWithoutCallingApi(string? number)
    {
        var repository = new FakeRepository(new BceCompany("AC", ["69102"]));
        await Assert.ThrowsExactlyAsync<RegisterException.InvalidBceException>(
            () => new BceVerificationService(repository).VerifyNotaryAsync(number));
        Assert.AreEqual(0, repository.Calls);
    }

    [TestMethod]
    public async Task ValidActiveNotaryNumberIsNormalized()
    {
        var repository = new FakeRepository(new BceCompany("AC", ["69.102"]));
        var result = await new BceVerificationService(repository).VerifyNotaryAsync("BE 0999.999.922");
        Assert.AreEqual(Number, result);
        Assert.AreEqual(Number, repository.LastNumber);
    }

    [TestMethod]
    [DataRow(null, null)]
    [DataRow("ST", "69102")]
    [DataRow("AC", "69101")]
    [DataRow("AC", "")]
    public async Task NonNotarialOrInactiveCompanyIsRejected(string? status, string? code)
    {
        var repository = new FakeRepository(status == null ? null : new BceCompany(status, [code!]));
        await Assert.ThrowsExactlyAsync<RegisterException.InvalidBceException>(
            () => new BceVerificationService(repository).VerifyNotaryAsync(Number));
    }

    [TestMethod]
    public async Task UnavailableApiDoesNotValidateNumber()
    {
        var repository = new FakeRepository(null) { Unavailable = true };
        await Assert.ThrowsExactlyAsync<RegisterException.BceUnavailableException>(
            () => new BceVerificationService(repository).VerifyNotaryAsync(Number));
    }

    private sealed class FakeRepository(BceCompany? company) : IBceRepository
    {
        public int Calls { get; private set; }
        public string? LastNumber { get; private set; }
        public bool Unavailable { get; init; }
        public Task<BceCompany?> GetCompanyAsync(string bceNumber)
        {
            Calls++;
            LastNumber = bceNumber;
            if (Unavailable) throw new RegisterException.BceUnavailableException("API indisponible");
            return Task.FromResult(company);
        }
    }
}
