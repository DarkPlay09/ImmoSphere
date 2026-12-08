using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;

namespace ImmoSphere.Domain.Tests.Services;

/// <summary>Page « Mon profil » de l'espace agence (UC26, US 26.10).</summary>
[TestClass]
public sealed class ProfilAgentServiceTest
{
    private const string Agent = "identity-agent";

    private StubProfilAgentRepository _repository = null!;
    private ProfilAgentService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _repository = new StubProfilAgentRepository();
        _service = new ProfilAgentService(
            _repository,
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 31, 23, 30, 0, TimeSpan.Zero)));
    }

    [TestMethod]
    public async Task StatsShouldCoverTheCurrentCalendarMonth()
    {
        await _service.GetProfilAsync(Agent, CancellationToken.None);

        Assert.AreEqual(Agent, _repository.ReceivedUserId);
        Assert.AreEqual(
            new PeriodeMois(
                new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            _repository.ReceivedMois);
    }

    [TestMethod]
    [DataRow(4.86, 4.9)]
    [DataRow(4.25, 4.3)]
    [DataRow(5.0, 5.0)]
    public async Task AverageRatingShouldBeRoundedToOneDecimal(double moyenne, double attendu)
    {
        _repository.Profil = Profil(moyenne);

        var profil = await _service.GetProfilAsync(Agent, CancellationToken.None);

        Assert.AreEqual(attendu, profil.Statistiques.NoteMoyenne);
    }

    [TestMethod]
    public async Task AgentWithoutRatedReviewShouldKeepNoRating()
    {
        _repository.Profil = Profil(null);

        var profil = await _service.GetProfilAsync(Agent, CancellationToken.None);

        Assert.IsNull(profil.Statistiques.NoteMoyenne);
    }

    [TestMethod]
    public async Task UserWithoutAgencyShouldBeRefused()
    {
        _repository.Profil = null;

        await Assert.ThrowsExactlyAsync<AgenceNonRattacheeException>(
            () => _service.GetProfilAsync(Agent, CancellationToken.None));
    }

    private static ProfilAgent Profil(double? moyenne) => new(
        new IdentiteAgent("Thomas", "Dupont", "thomas@horizon.be", true, null, null, false),
        new AgenceDeLAgent(3, "Horizon Immo Liège", "508.214", null),
        new StatistiquesAgent(24, 42, moyenne, moyenne is null ? 0 : 12));

    private sealed class StubProfilAgentRepository : IProfilAgentRepository
    {
        public ProfilAgent? Profil { get; set; } = ProfilAgentServiceTest.Profil(4.9);
        public string? ReceivedUserId { get; private set; }
        public PeriodeMois? ReceivedMois { get; private set; }

        public Task<ProfilAgent?> GetProfilAsync(string identityUserId, PeriodeMois mois, CancellationToken cancellationToken)
        {
            ReceivedUserId = identityUserId;
            ReceivedMois = mois;
            return Task.FromResult(Profil);
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset maintenant) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => maintenant;
    }
}
