using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;

namespace ImmoSphere.Domain.Tests.Services;

/// <summary>Retrait du rôle de gestionnaire (N4 / D1) : succès, soi-même, dernier gestionnaire, autre agence, non-gestionnaire.</summary>
[TestClass]
public sealed class RetraitRoleGestionnaireServiceTest
{
    private const string Gestionnaire1 = "identity-g1";
    private const string Gestionnaire2 = "identity-g2";
    private const string AgentSimple = "identity-agent";
    private const int AgenceId = 1;
    private const int AutreAgenceId = 2;
    private const int Gestionnaire1Id = 10;
    private const int Gestionnaire2Id = 11;
    private const int AgentSimpleId = 12;
    private const int GestionnaireAutreAgenceId = 20;

    private FakeGestionAgenceRepository _gestion = null!;
    private FakeRetraitRepository _retrait = null!;
    private FakeEquipeRepository _equipe = null!;
    private RetraitRoleGestionnaireService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _gestion = new FakeGestionAgenceRepository();
        _gestion.Gestionnaires[Gestionnaire1] = new GestionnaireAgence(true, AgenceId);
        _gestion.Gestionnaires[Gestionnaire2] = new GestionnaireAgence(true, AgenceId);
        _gestion.Gestionnaires[AgentSimple] = new GestionnaireAgence(false, AgenceId);

        _retrait = new FakeRetraitRepository();
        _retrait.Cibles[Gestionnaire1Id] = new CibleRetraitRoleGestionnaire(Gestionnaire1Id, AgenceId, Gestionnaire1, true);
        _retrait.Cibles[Gestionnaire2Id] = new CibleRetraitRoleGestionnaire(Gestionnaire2Id, AgenceId, Gestionnaire2, true);
        _retrait.Cibles[AgentSimpleId] = new CibleRetraitRoleGestionnaire(AgentSimpleId, AgenceId, AgentSimple, false);
        _retrait.Cibles[GestionnaireAutreAgenceId] = new CibleRetraitRoleGestionnaire(GestionnaireAutreAgenceId, AutreAgenceId, "identity-autre", true);

        _equipe = new FakeEquipeRepository();
        _service = new RetraitRoleGestionnaireService(_gestion, _retrait, _equipe);
    }

    [TestMethod]
    public async Task RetirerRoleShouldDemoteOtherManagerOfSameAgency()
    {
        var resultat = await _service.RetirerRoleAsync(Gestionnaire1, Gestionnaire2Id, CancellationToken.None);

        Assert.AreEqual(AgenceId, resultat.AgenceId);
        Assert.AreEqual(RoleMembreEquipe.AgentImmobilier, resultat.Membre.Role);
        Assert.AreEqual((Gestionnaire2Id, AgenceId), _retrait.Retire);
    }

    [TestMethod]
    public async Task RetirerRoleShouldRejectSelfDemotion()
    {
        var erreur = await Assert.ThrowsExactlyAsync<ConflitEquipeAgenceException>(
            () => _service.RetirerRoleAsync(Gestionnaire1, Gestionnaire1Id, CancellationToken.None));

        Assert.AreEqual(ConflitEquipeAgence.RetraitDeSoiMeme, erreur.Conflit);
        Assert.IsNull(_retrait.Retire);
    }

    [TestMethod]
    public async Task RetirerRoleShouldRejectLastManagerOfAgency()
    {
        _retrait.NbGestionnaires = 1;

        var erreur = await Assert.ThrowsExactlyAsync<ConflitEquipeAgenceException>(
            () => _service.RetirerRoleAsync(Gestionnaire1, Gestionnaire2Id, CancellationToken.None));

        Assert.AreEqual(ConflitEquipeAgence.DernierGestionnaire, erreur.Conflit);
        Assert.IsNull(_retrait.Retire);
    }

    [TestMethod]
    public async Task RetirerRoleShouldForbidTargetFromAnotherAgency()
    {
        await Assert.ThrowsExactlyAsync<AgentAutreAgenceInterditException>(
            () => _service.RetirerRoleAsync(Gestionnaire1, GestionnaireAutreAgenceId, CancellationToken.None));

        Assert.IsNull(_retrait.Retire);
    }

    [TestMethod]
    public async Task RetirerRoleShouldForbidNonManagerCaller()
    {
        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.RetirerRoleAsync(AgentSimple, Gestionnaire2Id, CancellationToken.None));

        Assert.IsNull(_retrait.Retire);
    }

    [TestMethod]
    public async Task RetirerRoleShouldRejectNonManagerTarget()
    {
        var erreur = await Assert.ThrowsExactlyAsync<ConflitEquipeAgenceException>(
            () => _service.RetirerRoleAsync(Gestionnaire1, AgentSimpleId, CancellationToken.None));

        Assert.AreEqual(ConflitEquipeAgence.NonGestionnaire, erreur.Conflit);
        Assert.IsNull(_retrait.Retire);
    }

    private sealed class FakeRetraitRepository : IRetraitRoleGestionnaireRepository
    {
        public Dictionary<int, CibleRetraitRoleGestionnaire> Cibles { get; } = new();
        public int NbGestionnaires { get; set; } = 2;
        public (int AgentId, int AgenceId)? Retire { get; private set; }

        public Task<CibleRetraitRoleGestionnaire?> FindCibleAsync(int agentId, CancellationToken cancellationToken) =>
            Task.FromResult(Cibles.GetValueOrDefault(agentId));

        public Task<int> CountGestionnairesAsync(int agenceId, CancellationToken cancellationToken) =>
            Task.FromResult(NbGestionnaires);

        public Task<bool> RetirerRoleGestionnaireAsync(int agentId, int agenceId, CancellationToken cancellationToken)
        {
            Retire = (agentId, agenceId);
            return Task.FromResult(true);
        }
    }

    private sealed class FakeEquipeRepository : IEquipeAgenceRepository
    {
        public Task<IReadOnlyList<MembreEquipeAgence>> ListMembresAsync(
            int agenceId, RechercheEquipeAgence recherche, int limite, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<MembreEquipeAgence>>([]);

        public Task<MembreEquipeAgence?> FindMembreAsync(int agenceId, int agentId, CancellationToken cancellationToken) =>
            Task.FromResult<MembreEquipeAgence?>(new MembreEquipeAgence(
                agentId, "Julie", "Martin", null, RoleMembreEquipe.AgentImmobilier,
                new ContactMembreEquipe("julie@example.test", null), 2, StatutMembreEquipe.Actif));
    }

    private sealed class FakeGestionAgenceRepository : IGestionAgenceRepository
    {
        public Dictionary<string, GestionnaireAgence> Gestionnaires { get; } = [];

        public Task<GestionnaireAgence?> FindGestionnaireAsync(string identityUserId, CancellationToken cancellationToken) =>
            Task.FromResult(Gestionnaires.GetValueOrDefault(identityUserId));

        public Task<ProfilGestionAgence?> GetProfilAsync(int agenceId, CancellationToken cancellationToken) =>
            Task.FromResult<ProfilGestionAgence?>(new ProfilGestionAgence { Id = agenceId, Nom = "Immo Meuse" });

        public Task<bool> UpdateProfilAsync(int agenceId, ModificationProfilAgence modification, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<string?> ReplaceLogoAsync(int agenceId, string? chemin, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
