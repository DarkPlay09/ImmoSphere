using ImmoSphere.Domain.Core.Profil;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;

namespace ImmoSphere.Domain.Tests.Services;

/// <summary>Changement de mot de passe depuis le profil (UC26, US 26.10).</summary>
[TestClass]
public sealed class ChangementMotDePasseServiceTest
{
    private const string UserId = "identity-agent";
    private const string Actuel = "Ancien-motdepasse1";

    private StubMotDePasseRepository _repository = null!;
    private ChangementMotDePasseService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _repository = new StubMotDePasseRepository();
        _service = new ChangementMotDePasseService(_repository);
    }

    [TestMethod]
    public async Task CompliantPasswordShouldBeSentToTheAccount()
    {
        var resultat = await _service.ChangerAsync(UserId, Actuel, "Nouveau-mdp9");

        Assert.AreEqual(ResultatChangementMotDePasse.Succes, resultat);
        Assert.AreEqual((UserId, Actuel, "Nouveau-mdp9"), _repository.Received);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("Court-1")]
    [DataRow("sans-majuscule1")]
    [DataRow("Sans-chiffre")]
    [DataRow("SansSpecial1")]
    public async Task NonCompliantPasswordShouldBeRefusedWithoutReachingTheAccount(string? nouveau)
    {
        var resultat = await _service.ChangerAsync(UserId, Actuel, nouveau);

        Assert.AreEqual(ResultatChangementMotDePasse.NouveauMotDePasseRefuse, resultat);
        Assert.IsNull(_repository.Received);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    public async Task MissingCurrentPasswordShouldBeIncorrect(string? actuel)
    {
        var resultat = await _service.ChangerAsync(UserId, actuel, "Nouveau-mdp9");

        Assert.AreEqual(ResultatChangementMotDePasse.MotDePasseActuelIncorrect, resultat);
        Assert.IsNull(_repository.Received);
    }

    [TestMethod]
    public async Task AccountRefusalShouldBeReturnedAsIs()
    {
        _repository.Resultat = ResultatChangementMotDePasse.MotDePasseActuelIncorrect;

        var resultat = await _service.ChangerAsync(UserId, "faux", "Nouveau-mdp9");

        Assert.AreEqual(ResultatChangementMotDePasse.MotDePasseActuelIncorrect, resultat);
    }

    private sealed class StubMotDePasseRepository : IMotDePasseRepository
    {
        public ResultatChangementMotDePasse Resultat { get; set; } = ResultatChangementMotDePasse.Succes;
        public (string UserId, string Actuel, string Nouveau)? Received { get; private set; }

        public Task<ResultatChangementMotDePasse> ChangerAsync(string identityUserId, string actuel, string nouveau)
        {
            Received = (identityUserId, actuel, nouveau);
            return Task.FromResult(Resultat);
        }
    }
}
