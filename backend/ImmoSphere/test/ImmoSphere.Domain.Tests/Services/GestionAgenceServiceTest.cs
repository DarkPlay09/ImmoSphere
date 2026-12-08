using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public sealed class GestionAgenceServiceTest
{
    private const string Gestionnaire = "identity-gestionnaire";
    private const string AgentSimple = "identity-agent";
    private const string GestionnaireSansAgence = "identity-sans-agence";
    private const int AgenceId = 1;
    private const int AutreAgenceId = 2;
    private static readonly DateTimeOffset Maintenant = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);

    private FakeGestionAgenceRepository _repository = null!;
    private FakeStorage _storage = null!;
    private GestionAgenceService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _repository = new FakeGestionAgenceRepository();
        _repository.Gestionnaires[Gestionnaire] = new GestionnaireAgence(true, AgenceId);
        _repository.Gestionnaires[AgentSimple] = new GestionnaireAgence(false, AgenceId);
        _repository.Gestionnaires[GestionnaireSansAgence] = new GestionnaireAgence(true, null);
        _repository.Agences[AgenceId] = Profil(AgenceId, "Immo Meuse");
        _repository.Agences[AutreAgenceId] = Profil(AutreAgenceId, "Habitat Mosan");
        _storage = new FakeStorage();
        _service = new GestionAgenceService(_repository, _storage, new ConfigurationAnnonces(), new FixedTimeProvider(Maintenant));
    }

    [TestMethod]
    public async Task GetProfilShouldReturnTheAgencyOfTheConnectedManager()
    {
        var profil = await _service.GetProfilAsync(Gestionnaire, CancellationToken.None);

        Assert.AreEqual(AgenceId, profil.Id);
        Assert.AreEqual("Immo Meuse", profil.Nom);
        Assert.AreEqual("BE 0824.512.908", profil.Bce);
    }

    [TestMethod]
    public async Task UpdateProfilShouldSaveTheNormalizedFieldsOfItsOwnAgencyOnly()
    {
        var modification = Modification();
        modification.Nom = "  Immo Meuse Liège  ";
        modification.Perimetres = ["Liège Centre", " Guillemins ", "liège centre", ""];

        var profil = await _service.UpdateProfilAsync(Gestionnaire, modification, CancellationToken.None);

        Assert.AreEqual(AgenceId, _repository.UpdatedAgenceId);
        Assert.AreEqual("Immo Meuse Liège", profil.Nom);
        CollectionAssert.AreEqual(new[] { "Liège Centre", "Guillemins" }, profil.Perimetres.ToArray());
        Assert.AreEqual("Habitat Mosan", _repository.Agences[AutreAgenceId].Nom);
    }

    [TestMethod]
    public async Task UpdateProfilShouldNeverChangeTheBceOrTheIpiNumber()
    {
        var profil = await _service.UpdateProfilAsync(Gestionnaire, Modification(), CancellationToken.None);

        Assert.AreEqual("BE 0824.512.908", profil.Bce);
        Assert.AreEqual("IPI 508.214", profil.NumeroIpi);
    }

    [TestMethod]
    public async Task NonManagerShouldBeRefused()
    {
        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.GetProfilAsync(AgentSimple, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.UpdateProfilAsync("identity-inconnu", Modification(), CancellationToken.None));
        Assert.IsNull(_repository.UpdatedAgenceId);
    }

    [TestMethod]
    public async Task ManagerWithoutAgencyShouldGetNotFound()
    {
        await Assert.ThrowsExactlyAsync<AgenceNonRattacheeException>(
            () => _service.GetProfilAsync(GestionnaireSansAgence, CancellationToken.None));
    }

    [TestMethod]
    [DataRow("", null, null, null, RegleProfilAgence.NomRequis)]
    [DataRow("Immo", "pas-un-mail", null, null, RegleProfilAgence.EmailInvalide)]
    [DataRow("Immo", null, "12ab", null, RegleProfilAgence.TelephoneInvalide)]
    [DataRow("Immo", null, null, "ftp://immo.be", RegleProfilAgence.SiteWebInvalide)]
    public async Task InvalidFieldShouldBeRefusedWithItsRule(
        string nom, string? mail, string? telephone, string? siteWeb, RegleProfilAgence regle)
    {
        var modification = Modification();
        modification.Nom = nom;
        modification.Mail = mail;
        modification.Telephone = telephone;
        modification.SiteWeb = siteWeb;

        var exception = await Assert.ThrowsExactlyAsync<ProfilAgenceInvalideException>(
            () => _service.UpdateProfilAsync(Gestionnaire, modification, CancellationToken.None));

        Assert.AreEqual(regle, exception.Regle);
        Assert.IsNull(_repository.UpdatedAgenceId);
    }

    [TestMethod]
    public async Task FoundingYearInTheFutureShouldBeRefused()
    {
        var modification = Modification();
        modification.AnneeFondation = Maintenant.Year + 1;

        var exception = await Assert.ThrowsExactlyAsync<ProfilAgenceInvalideException>(
            () => _service.UpdateProfilAsync(Gestionnaire, modification, CancellationToken.None));

        Assert.AreEqual(RegleProfilAgence.AnneeFondationInvalide, exception.Regle);
    }

    [TestMethod]
    public async Task EmptyFoundingYearShouldBeAcceptedBecauseItIsOptional()
    {
        var modification = Modification();
        modification.AnneeFondation = null;

        var profil = await _service.UpdateProfilAsync(Gestionnaire, modification, CancellationToken.None);

        Assert.AreEqual(AgenceId, _repository.UpdatedAgenceId);
        Assert.IsNull(profil.AnneeFondation);
    }

    [TestMethod]
    [DataRow(ReferentielGestionAgence.AnneeFondationMin)]
    [DataRow(2026)]
    public async Task FoundingYearWithinBoundsShouldBeAccepted(int annee)
    {
        var modification = Modification();
        modification.AnneeFondation = annee;

        var profil = await _service.UpdateProfilAsync(Gestionnaire, modification, CancellationToken.None);

        Assert.AreEqual(annee, profil.AnneeFondation);
    }

    [TestMethod]
    public async Task FoundingYearBeforeTheMinimumShouldBeRefused()
    {
        var modification = Modification();
        modification.AnneeFondation = ReferentielGestionAgence.AnneeFondationMin - 1;

        var exception = await Assert.ThrowsExactlyAsync<ProfilAgenceInvalideException>(
            () => _service.UpdateProfilAsync(Gestionnaire, modification, CancellationToken.None));

        Assert.AreEqual(RegleProfilAgence.AnneeFondationInvalide, exception.Regle);
    }

    [TestMethod]
    public async Task UnknownClosedListValueShouldBeRefused()
    {
        var modification = Modification();
        modification.Services = ["VENTE", "CHATEAUX_HANTES"];

        var exception = await Assert.ThrowsExactlyAsync<ProfilAgenceInvalideException>(
            () => _service.UpdateProfilAsync(Gestionnaire, modification, CancellationToken.None));

        Assert.AreEqual(RegleProfilAgence.ValeurInconnue, exception.Regle);
    }

    [TestMethod]
    public async Task ReplaceLogoShouldStoreARasterImageAndRefuseAnSvg()
    {
        byte[] png = [137, 80, 78, 71, 13, 10, 26, 10, 0];
        var profil = await _service.ReplaceLogoAsync(Gestionnaire, png, "image/png", CancellationToken.None);
        Assert.AreEqual($"/uploads/agences/{AgenceId}/logo.png", profil.Logo);

        var exception = await Assert.ThrowsExactlyAsync<ProfilAgenceInvalideException>(
            () => _service.ReplaceLogoAsync(Gestionnaire, "<svg/>"u8.ToArray(), "image/svg+xml", CancellationToken.None));
        Assert.AreEqual(RegleProfilAgence.LogoInvalide, exception.Regle);
    }

    private static ProfilGestionAgence Profil(int id, string nom) => new()
    {
        Id = id,
        Nom = nom,
        Bce = "BE 0824.512.908",
        NumeroIpi = "IPI 508.214",
    };

    private static ModificationProfilAgence Modification() => new()
    {
        Nom = "Immo Meuse",
        FormeJuridique = "SRL",
        AnneeFondation = 2018,
        CodePostal = "4000",
        Region = "WALLONIE",
        Telephone = "+32 4 220 58 70",
        Mail = "contact@immo-meuse.be",
        SiteWeb = "https://www.immo-meuse.be",
        Typologies = ["APPARTEMENTS"],
        Langues = ["fr", "nl"],
        Services = ["VENTE"],
    };

    private sealed class FakeGestionAgenceRepository : IGestionAgenceRepository
    {
        public Dictionary<string, GestionnaireAgence> Gestionnaires { get; } = [];
        public Dictionary<int, ProfilGestionAgence> Agences { get; } = [];
        public int? UpdatedAgenceId { get; private set; }

        public Task<GestionnaireAgence?> FindGestionnaireAsync(string identityUserId, CancellationToken cancellationToken) =>
            Task.FromResult(Gestionnaires.GetValueOrDefault(identityUserId));

        public Task<ProfilGestionAgence?> GetProfilAsync(int agenceId, CancellationToken cancellationToken) =>
            Task.FromResult(Agences.GetValueOrDefault(agenceId));

        public Task<bool> UpdateProfilAsync(int agenceId, ModificationProfilAgence modification, CancellationToken cancellationToken)
        {
            UpdatedAgenceId = agenceId;
            var actuel = Agences[agenceId];
            Agences[agenceId] = new ProfilGestionAgence
            {
                Id = agenceId,
                Bce = actuel.Bce,
                NumeroIpi = actuel.NumeroIpi,
                Logo = actuel.Logo,
                Nom = modification.Nom,
                AnneeFondation = modification.AnneeFondation,
                Perimetres = modification.Perimetres,
            };
            return Task.FromResult(true);
        }

        public Task<string?> ReplaceLogoAsync(int agenceId, string? chemin, CancellationToken cancellationToken)
        {
            string? ancien = Agences[agenceId].Logo;
            Agences[agenceId].Logo = chemin;
            return Task.FromResult(ancien);
        }
    }

    private sealed class FakeStorage : IBienAssetStorage
    {
        public Task<string> SaveAsync(int bienId, string relativeRoot, ReadOnlyMemory<byte> content, string extension, CancellationToken cancellationToken) =>
            Task.FromResult($"/{relativeRoot}/{bienId}/logo{extension}");

        public Task DeleteAsync(string path, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class FixedTimeProvider(DateTimeOffset maintenant) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => maintenant;
    }
}
