using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Tests.Services;

/// <summary>Définition d'un agent comme gestionnaire (UC27, US 27.3).</summary>
[TestClass]
public sealed class PromotionGestionnaireServiceTest
{
    private const string Gestionnaire = "identity-gestionnaire";
    private const string AgentSimple = "identity-agent";
    private const int AgenceId = 1;
    private const int AutreAgenceId = 2;
    private const int GestionnaireId = 8;
    private const int AgentId = 11;
    private const int AgentAutreAgenceId = 30;
    private const int AgentSansEmailId = 12;

    private FakeGestionAgenceRepository _gestion = null!;
    private FakeRattachementAgentRepository _rattachement = null!;
    private FakeNotification _notification = null!;
    private PromotionGestionnaireService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _gestion = new FakeGestionAgenceRepository();
        _gestion.Gestionnaires[Gestionnaire] = new GestionnaireAgence(true, AgenceId);
        _gestion.Gestionnaires[AgentSimple] = new GestionnaireAgence(false, AgenceId);
        _rattachement = new FakeRattachementAgentRepository();
        _rattachement.Ajouter(AgenceId, new AgentARetirer(AgentId, "Claire", "claire@example.test", false, "identity-claire"));
        _rattachement.Ajouter(AgenceId, new AgentARetirer(GestionnaireId, "Noah", "noah@example.test", true, Gestionnaire));
        _rattachement.Ajouter(AgenceId, new AgentARetirer(AgentSansEmailId, "Julien", null, false, "identity-julien"));
        _rattachement.Ajouter(AutreAgenceId, new AgentARetirer(AgentAutreAgenceId, "Autre", "autre@example.test", false, "identity-autre"));
        _notification = new FakeNotification();
        _service = new PromotionGestionnaireService(_gestion, _rattachement, new FakeEquipeAgenceRepository(), _notification);
    }

    [TestMethod]
    public async Task PromotionShouldGiveTheManagerRoleAndNotifyTheAgent()
    {
        var membre = await _service.PromouvoirAsync(Gestionnaire, AgentId, CancellationToken.None);

        Assert.AreEqual((AgentId, AgenceId), _rattachement.Promu);
        Assert.AreEqual(RoleMembreEquipe.AgentGestionnaire, membre.Role);
        CollectionAssert.AreEqual(new[] { "promotion:claire@example.test:Claire:Immo Meuse" }, _notification.Envois);
    }

    [TestMethod]
    public async Task AgentOfAnotherAgencyShouldGetNotFoundAndKeepItsRole()
    {
        await Assert.ThrowsExactlyAsync<AgentNotFoundException>(
            () => _service.PromouvoirAsync(Gestionnaire, AgentAutreAgenceId, CancellationToken.None));

        Assert.IsNull(_rattachement.Promu);
        Assert.IsEmpty(_notification.Envois);
    }

    [TestMethod]
    public async Task UnknownAgentOrNonAgentAccountShouldGetNotFound()
    {
        // Un client rattaché à l'agence n'est pas un agent : le dépôt ne le renvoie pas, comme un identifiant inconnu.
        await Assert.ThrowsExactlyAsync<AgentNotFoundException>(
            () => _service.PromouvoirAsync(Gestionnaire, 999, CancellationToken.None));
    }

    [TestMethod]
    public async Task AlreadyManagerShouldGetAConflict()
    {
        var erreur = await Assert.ThrowsExactlyAsync<ConflitEquipeAgenceException>(
            () => _service.PromouvoirAsync(Gestionnaire, GestionnaireId, CancellationToken.None));

        Assert.AreEqual(ConflitEquipeAgence.DejaGestionnaire, erreur.Conflit);
        Assert.IsNull(_rattachement.Promu);
    }

    [TestMethod]
    public async Task ConcurrentPromotionShouldGiveTheSecondManagerAConflict()
    {
        _rattachement.PromotionConcurrente = true;

        var erreur = await Assert.ThrowsExactlyAsync<ConflitEquipeAgenceException>(
            () => _service.PromouvoirAsync(Gestionnaire, AgentId, CancellationToken.None));

        Assert.AreEqual(ConflitEquipeAgence.DejaGestionnaire, erreur.Conflit);
        Assert.IsEmpty(_notification.Envois);
    }

    [TestMethod]
    public async Task ConcurrentRemovalShouldGiveNotFound()
    {
        _rattachement.RetraitConcurrent = true;

        await Assert.ThrowsExactlyAsync<AgentNotFoundException>(
            () => _service.PromouvoirAsync(Gestionnaire, AgentId, CancellationToken.None));
    }

    [TestMethod]
    public async Task NonManagerShouldBeRefusedBeforeAnyChange()
    {
        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.PromouvoirAsync(AgentSimple, AgentId, CancellationToken.None));

        Assert.IsNull(_rattachement.Promu);
    }

    [TestMethod]
    public async Task AgentWithoutEmailShouldBePromotedWithoutNotification()
    {
        await _service.PromouvoirAsync(Gestionnaire, AgentSansEmailId, CancellationToken.None);

        Assert.AreEqual((AgentSansEmailId, AgenceId), _rattachement.Promu);
        Assert.IsEmpty(_notification.Envois);
    }

    private sealed class FakeRattachementAgentRepository : IRattachementAgentRepository
    {
        private readonly Dictionary<(int AgenceId, int AgentId), AgentARetirer> _agents = [];

        public bool PromotionConcurrente { get; set; }
        public bool RetraitConcurrent { get; set; }
        public (int AgentId, int AgenceId)? Promu { get; private set; }

        public void Ajouter(int agenceId, AgentARetirer agent) => _agents[(agenceId, agent.Id)] = agent;

        public Task<AgentARetirer?> FindAgentAsync(int agenceId, int agentId, CancellationToken cancellationToken) =>
            Task.FromResult(_agents.GetValueOrDefault((agenceId, agentId)));

        public Task<bool> PromouvoirGestionnaireAsync(int agentId, int agenceId, CancellationToken cancellationToken)
        {
            if (PromotionConcurrente)
            {
                _agents[(agenceId, agentId)] = _agents[(agenceId, agentId)] with { EstGestionnaire = true };
                return Task.FromResult(false);
            }

            if (RetraitConcurrent)
            {
                _agents.Remove((agenceId, agentId));
                return Task.FromResult(false);
            }

            Promu = (agentId, agenceId);
            return Task.FromResult(true);
        }

        public Task<ProfessionnelTrouve?> FindProfessionnelAsync(string email, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> RattacherAsync(int agentId, int agenceId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<int> CountGestionnairesAsync(int agenceId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> HasAnnoncesEnCoursAsync(int agentId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> DetacherAsync(int agentId, int agenceId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class FakeEquipeAgenceRepository : IEquipeAgenceRepository
    {
        public Task<IReadOnlyList<MembreEquipeAgence>> ListMembresAsync(
            int agenceId, RechercheEquipeAgence recherche, int limite, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<MembreEquipeAgence?> FindMembreAsync(int agenceId, int agentId, CancellationToken cancellationToken) =>
            Task.FromResult<MembreEquipeAgence?>(new MembreEquipeAgence(
                agentId, "Claire", "Renard", null, RoleMembreEquipe.AgentGestionnaire,
                new ContactMembreEquipe("claire@example.test", null), 0, StatutMembreEquipe.Actif));
    }

    private sealed class FakeNotification : INotificationEquipeAgence
    {
        public List<string> Envois { get; } = [];

        public Task NotifierRattachementAsync(string email, string prenom, string nomAgence) =>
            throw new NotSupportedException();

        public Task NotifierRetraitAsync(string email, string prenom, string nomAgence) =>
            throw new NotSupportedException();

        public Task NotifierPromotionGestionnaireAsync(string email, string prenom, string nomAgence)
        {
            Envois.Add($"promotion:{email}:{prenom}:{nomAgence}");
            return Task.CompletedTask;
        }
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
