using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public sealed class EquipeAgenceServiceTest
{
    private const string Gestionnaire = "identity-gestionnaire";
    private const string AgentSimple = "identity-agent";
    private const string GestionnaireSansAgence = "identity-sans-agence";
    private const int AgenceId = 1;

    private FakeGestionAgenceRepository _gestion = null!;
    private FakeEquipeAgenceRepository _equipe = null!;
    private EquipeAgenceService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _gestion = new FakeGestionAgenceRepository();
        _gestion.Gestionnaires[Gestionnaire] = new GestionnaireAgence(true, AgenceId);
        _gestion.Gestionnaires[AgentSimple] = new GestionnaireAgence(false, AgenceId);
        _gestion.Gestionnaires[GestionnaireSansAgence] = new GestionnaireAgence(true, null);
        _equipe = new FakeEquipeAgenceRepository();
        _service = new EquipeAgenceService(_gestion, _equipe);
    }

    [TestMethod]
    public async Task ListShouldReadTheTeamOfTheManagersOwnAgencyWithTheSafetyLimit()
    {
        var membres = await _service.ListMembresAsync(Gestionnaire, null, null, CancellationToken.None);

        Assert.AreEqual(1, membres.Count);
        Assert.AreEqual(AgenceId, _equipe.AgenceId);
        Assert.AreEqual(ReferentielEquipeAgence.NombreMaxMembres, _equipe.Limite);
        Assert.AreEqual(new RechercheEquipeAgence(null, null), _equipe.Recherche);
    }

    [TestMethod]
    public async Task ListShouldTrimTheSearchAndReadTheRoleCode()
    {
        await _service.ListMembresAsync(Gestionnaire, "  renard ", "AGENT_IMMOBILIER", CancellationToken.None);

        Assert.AreEqual(new RechercheEquipeAgence("renard", RoleMembreEquipe.AgentImmobilier), _equipe.Recherche);
    }

    [TestMethod]
    public async Task BlankSearchAndRoleShouldMeanNoFilter()
    {
        await _service.ListMembresAsync(Gestionnaire, "   ", " ", CancellationToken.None);

        Assert.AreEqual(new RechercheEquipeAgence(null, null), _equipe.Recherche);
    }

    [TestMethod]
    public async Task NonManagerShouldBeRefusedBeforeAnyRead()
    {
        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.ListMembresAsync(AgentSimple, null, null, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.ListMembresAsync("identity-inconnu", null, null, CancellationToken.None));
        Assert.IsNull(_equipe.AgenceId);
    }

    [TestMethod]
    public async Task ManagerWithoutAgencyShouldGetNotFound()
    {
        await Assert.ThrowsExactlyAsync<AgenceNonRattacheeException>(
            () => _service.ListMembresAsync(GestionnaireSansAgence, null, null, CancellationToken.None));
    }

    [TestMethod]
    public async Task UnknownRoleShouldBeRefused()
    {
        var erreur = await Assert.ThrowsExactlyAsync<ProfilAgenceInvalideException>(
            () => _service.ListMembresAsync(Gestionnaire, null, "ADMINISTRATEUR", CancellationToken.None));

        Assert.AreEqual(RegleProfilAgence.ValeurInconnue, erreur.Regle);
    }

    [TestMethod]
    public async Task TooLongSearchShouldBeRefused()
    {
        string recherche = new('a', ReferentielEquipeAgence.LongueurMaxRecherche + 1);

        var erreur = await Assert.ThrowsExactlyAsync<ProfilAgenceInvalideException>(
            () => _service.ListMembresAsync(Gestionnaire, recherche, null, CancellationToken.None));

        Assert.AreEqual(RegleProfilAgence.TexteTropLong, erreur.Regle);
    }

    private sealed class FakeEquipeAgenceRepository : IEquipeAgenceRepository
    {
        public int? AgenceId { get; private set; }
        public RechercheEquipeAgence? Recherche { get; private set; }
        public int Limite { get; private set; }

        public Task<IReadOnlyList<MembreEquipeAgence>> ListMembresAsync(
            int agenceId, RechercheEquipeAgence recherche, int limite, CancellationToken cancellationToken)
        {
            AgenceId = agenceId;
            Recherche = recherche;
            Limite = limite;
            IReadOnlyList<MembreEquipeAgence> membres =
            [
                new(10, "Noah", "Lambert", null, RoleMembreEquipe.AgentGestionnaire,
                    new ContactMembreEquipe("noah.lambert@example.test", null), 3, StatutMembreEquipe.Actif),
            ];
            return Task.FromResult(membres);
        }

        public Task<MembreEquipeAgence?> FindMembreAsync(int agenceId, int agentId, CancellationToken cancellationToken) =>
            Task.FromResult<MembreEquipeAgence?>(null);
    }

    private sealed class FakeGestionAgenceRepository : IGestionAgenceRepository
    {
        public Dictionary<string, GestionnaireAgence> Gestionnaires { get; } = [];

        public Task<GestionnaireAgence?> FindGestionnaireAsync(string identityUserId, CancellationToken cancellationToken) =>
            Task.FromResult(Gestionnaires.GetValueOrDefault(identityUserId));

        public Task<ProfilGestionAgence?> GetProfilAsync(int agenceId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> UpdateProfilAsync(int agenceId, ModificationProfilAgence modification, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<string?> ReplaceLogoAsync(int agenceId, string? chemin, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
