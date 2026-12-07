using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Tests.Services;

/// <summary>Ajout d'un professionnel existant et retrait d'un agent (UC27).</summary>
[TestClass]
public sealed class RattachementAgentServiceTest
{
    private const string Gestionnaire = "identity-gestionnaire";
    private const string AgentSimple = "identity-agent";
    private const int AgenceId = 1;
    private const int AutreAgenceId = 2;
    private const int GestionnaireId = 8;
    private const int AgentId = 11;
    private const string EmailLibre = "antoine.laurent@example.test";

    private FakeGestionAgenceRepository _gestion = null!;
    private FakeRattachementAgentRepository _rattachement = null!;
    private FakeNotification _notification = null!;
    private RattachementAgentService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _gestion = new FakeGestionAgenceRepository();
        _gestion.Gestionnaires[Gestionnaire] = new GestionnaireAgence(true, AgenceId);
        _gestion.Gestionnaires[AgentSimple] = new GestionnaireAgence(false, AgenceId);
        _rattachement = new FakeRattachementAgentRepository();
        _rattachement.Professionnels[EmailLibre] =
            new ProfessionnelTrouve(20, "Antoine", "Laurent", EmailLibre, RoleMembreEquipe.AgentImmobilier, null);
        _rattachement.Agents[AgentId] = new AgentARetirer(AgentId, "Claire", "claire@example.test", false, "identity-claire");
        _rattachement.Agents[GestionnaireId] = new AgentARetirer(GestionnaireId, "Noah", "noah@example.test", true, Gestionnaire);
        _notification = new FakeNotification();
        _service = new RattachementAgentService(_gestion, _rattachement, new FakeEquipeAgenceRepository(), _notification);
    }

    [TestMethod]
    public async Task SearchShouldFindTheProfessionalByTrimmedExactEmail()
    {
        var candidat = await _service.RechercherCandidatAsync(Gestionnaire, $"  {EmailLibre} ", CancellationToken.None);

        Assert.AreEqual(EmailLibre, _rattachement.EmailCherche);
        Assert.AreEqual(EtatRattachementProfessionnel.AucuneAgence, candidat.Etat);
        Assert.AreEqual("Antoine", candidat.Prenom);
    }

    [TestMethod]
    [DataRow(AgenceId, EtatRattachementProfessionnel.DejaDansVotreAgence)]
    [DataRow(AutreAgenceId, EtatRattachementProfessionnel.AutreAgence)]
    public async Task SearchShouldTellWhereTheProfessionalAlreadyIs(int agenceDuProfessionnel, EtatRattachementProfessionnel attendu)
    {
        RattacherLeProfessionnelA(agenceDuProfessionnel);

        var candidat = await _service.RechercherCandidatAsync(Gestionnaire, EmailLibre, CancellationToken.None);

        Assert.AreEqual(attendu, candidat.Etat);
    }

    [TestMethod]
    public async Task UnknownAndNonProfessionalAccountsShouldGetTheSameNotFound()
    {
        // Le dépôt ne renvoie un compte que s'il a le rôle « Agent immobilier » : un client donne donc « introuvable ».
        await Assert.ThrowsExactlyAsync<AgentNotFoundException>(
            () => _service.RechercherCandidatAsync(Gestionnaire, "client.demo@example.test", CancellationToken.None));
        await Assert.ThrowsExactlyAsync<AgentNotFoundException>(
            () => _service.RechercherCandidatAsync(Gestionnaire, "inconnu@example.test", CancellationToken.None));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("   ")]
    [DataRow("pas-un-mail")]
    [DataRow("Antoine <antoine@example.test>")]
    public async Task InvalidEmailShouldBeRefusedBeforeAnyRead(string? email)
    {
        await Assert.ThrowsExactlyAsync<AgentEmailInvalideException>(
            () => _service.RechercherCandidatAsync(Gestionnaire, email, CancellationToken.None));
        Assert.IsNull(_rattachement.EmailCherche);
    }

    [TestMethod]
    public async Task TooLongEmailShouldBeRefused()
    {
        string email = new string('a', ReferentielRattachementAgent.LongueurMaxEmail) + "@example.test";

        await Assert.ThrowsExactlyAsync<AgentEmailInvalideException>(
            () => _service.AjouterAsync(Gestionnaire, email, CancellationToken.None));
    }

    [TestMethod]
    public async Task NonManagerShouldBeRefused()
    {
        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.AjouterAsync(AgentSimple, EmailLibre, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<AgenceManagerRequiredException>(
            () => _service.RetirerAsync(AgentSimple, AgentId, CancellationToken.None));
        Assert.IsNull(_rattachement.RattacheA);
        Assert.IsNull(_rattachement.Detache);
    }

    [TestMethod]
    public async Task AddShouldAttachToTheManagersAgencyAndNotifyTheProfessional()
    {
        var membre = await _service.AjouterAsync(Gestionnaire, EmailLibre, CancellationToken.None);

        Assert.AreEqual(AgenceId, _rattachement.RattacheA);
        Assert.AreEqual(20, membre.Id);
        CollectionAssert.AreEqual(new[] { $"rattachement:{EmailLibre}:Immo Meuse" }, _notification.Envois);
    }

    [TestMethod]
    [DataRow(AgenceId, ConflitEquipeAgence.DejaDansVotreAgence)]
    [DataRow(AutreAgenceId, ConflitEquipeAgence.DansUneAutreAgence)]
    public async Task AddShouldRefuseAProfessionalWhoAlreadyHasAnAgency(int agenceDuProfessionnel, ConflitEquipeAgence attendu)
    {
        RattacherLeProfessionnelA(agenceDuProfessionnel);

        var erreur = await Assert.ThrowsExactlyAsync<ConflitEquipeAgenceException>(
            () => _service.AjouterAsync(Gestionnaire, EmailLibre, CancellationToken.None));

        Assert.AreEqual(attendu, erreur.Conflit);
        Assert.IsNull(_rattachement.RattacheA);
        Assert.IsEmpty(_notification.Envois);
    }

    [TestMethod]
    public async Task AddShouldReportAConflictWhenAnotherManagerWonTheRace()
    {
        // La lecture voit le professionnel libre, mais un autre gestionnaire le rattache juste avant la mise à jour.
        _rattachement.RattachementConcurrent = AutreAgenceId;

        var erreur = await Assert.ThrowsExactlyAsync<ConflitEquipeAgenceException>(
            () => _service.AjouterAsync(Gestionnaire, EmailLibre, CancellationToken.None));

        Assert.AreEqual(ConflitEquipeAgence.DansUneAutreAgence, erreur.Conflit);
        Assert.IsEmpty(_notification.Envois);
    }

    [TestMethod]
    public async Task RemoveShouldDetachTheAgentAndNotifyIt()
    {
        await _service.RetirerAsync(Gestionnaire, AgentId, CancellationToken.None);

        Assert.AreEqual(AgentId, _rattachement.Detache);
        CollectionAssert.AreEqual(new[] { "retrait:claire@example.test:Immo Meuse" }, _notification.Envois);
    }

    [TestMethod]
    public async Task RemoveShouldRefuseAnAgentOfAnotherAgencyAsNotFound()
    {
        await Assert.ThrowsExactlyAsync<AgentNotFoundException>(
            () => _service.RetirerAsync(Gestionnaire, 999, CancellationToken.None));
        Assert.IsNull(_rattachement.Detache);
    }

    [TestMethod]
    public async Task ManagerShouldNotRemoveThemself()
    {
        var erreur = await Assert.ThrowsExactlyAsync<ConflitEquipeAgenceException>(
            () => _service.RetirerAsync(Gestionnaire, GestionnaireId, CancellationToken.None));

        Assert.AreEqual(ConflitEquipeAgence.RetraitDeSoiMeme, erreur.Conflit);
    }

    [TestMethod]
    public async Task LastManagerShouldNotBeRemoved()
    {
        _rattachement.Agents[30] = new AgentARetirer(30, "Léa", null, true, "identity-lea");
        _rattachement.NombreGestionnaires = 1;

        var erreur = await Assert.ThrowsExactlyAsync<ConflitEquipeAgenceException>(
            () => _service.RetirerAsync(Gestionnaire, 30, CancellationToken.None));

        Assert.AreEqual(ConflitEquipeAgence.DernierGestionnaire, erreur.Conflit);
        Assert.IsNull(_rattachement.Detache);
    }

    [TestMethod]
    public async Task AgentWithListingsInProgressShouldNotBeRemoved()
    {
        _rattachement.AgentsAvecAnnonces.Add(AgentId);

        var erreur = await Assert.ThrowsExactlyAsync<ConflitEquipeAgenceException>(
            () => _service.RetirerAsync(Gestionnaire, AgentId, CancellationToken.None));

        Assert.AreEqual(ConflitEquipeAgence.AnnoncesEnCours, erreur.Conflit);
        Assert.IsNull(_rattachement.Detache);
    }

    private void RattacherLeProfessionnelA(int agenceId) =>
        _rattachement.Professionnels[EmailLibre] = _rattachement.Professionnels[EmailLibre] with { AgenceId = agenceId };

    private sealed class FakeRattachementAgentRepository : IRattachementAgentRepository
    {
        public Dictionary<string, ProfessionnelTrouve> Professionnels { get; } = [];
        public Dictionary<int, AgentARetirer> Agents { get; } = [];
        public HashSet<int> AgentsAvecAnnonces { get; } = [];
        public int NombreGestionnaires { get; set; } = 2;
        public int? RattachementConcurrent { get; set; }
        public string? EmailCherche { get; private set; }
        public int? RattacheA { get; private set; }
        public int? Detache { get; private set; }

        public Task<ProfessionnelTrouve?> FindProfessionnelAsync(string email, CancellationToken cancellationToken)
        {
            EmailCherche = email;
            return Task.FromResult(Professionnels.GetValueOrDefault(email));
        }

        public Task<bool> RattacherAsync(int agentId, int agenceId, CancellationToken cancellationToken)
        {
            if (RattachementConcurrent is { } autre)
            {
                var professionnel = Professionnels.Values.Single(p => p.Id == agentId);
                Professionnels[professionnel.Email] = professionnel with { AgenceId = autre };
                return Task.FromResult(false);
            }

            RattacheA = agenceId;
            return Task.FromResult(true);
        }

        public Task<AgentARetirer?> FindAgentAsync(int agenceId, int agentId, CancellationToken cancellationToken) =>
            Task.FromResult(agenceId == AgenceId ? Agents.GetValueOrDefault(agentId) : null);

        public Task<int> CountGestionnairesAsync(int agenceId, CancellationToken cancellationToken) =>
            Task.FromResult(NombreGestionnaires);

        public Task<bool> HasAnnoncesEnCoursAsync(int agentId, CancellationToken cancellationToken) =>
            Task.FromResult(AgentsAvecAnnonces.Contains(agentId));

        public Task<bool> DetacherAsync(int agentId, int agenceId, CancellationToken cancellationToken)
        {
            Detache = agentId;
            return Task.FromResult(true);
        }

        public Task<bool> PromouvoirGestionnaireAsync(int agentId, int agenceId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class FakeEquipeAgenceRepository : IEquipeAgenceRepository
    {
        public Task<IReadOnlyList<MembreEquipeAgence>> ListMembresAsync(
            int agenceId, RechercheEquipeAgence recherche, int limite, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<MembreEquipeAgence?> FindMembreAsync(int agenceId, int agentId, CancellationToken cancellationToken) =>
            Task.FromResult<MembreEquipeAgence?>(new MembreEquipeAgence(
                agentId, "Antoine", "Laurent", null, RoleMembreEquipe.AgentImmobilier,
                new ContactMembreEquipe(EmailLibre, null), 0, StatutMembreEquipe.Actif));
    }

    private sealed class FakeNotification : INotificationEquipeAgence
    {
        public List<string> Envois { get; } = [];

        public Task NotifierRattachementAsync(string email, string prenom, string nomAgence)
        {
            Envois.Add($"rattachement:{email}:{nomAgence}");
            return Task.CompletedTask;
        }

        public Task NotifierRetraitAsync(string email, string prenom, string nomAgence)
        {
            Envois.Add($"retrait:{email}:{nomAgence}");
            return Task.CompletedTask;
        }

        public Task NotifierPromotionGestionnaireAsync(string email, string prenom, string nomAgence) =>
            throw new NotSupportedException();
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
