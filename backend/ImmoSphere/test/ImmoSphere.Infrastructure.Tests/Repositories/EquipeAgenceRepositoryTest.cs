using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

/// <summary>Équipe d'une agence (UC26, US 26.2) : agents de l'agence, recherche, rôle et biens attribués.</summary>
[TestClass]
public sealed class EquipeAgenceRepositoryTest
{
    private const int AgenceId = 1;
    private const int AutreAgenceId = 2;
    private const int GestionnaireId = 10;
    private const int AgentId = 11;
    private const int AgentEnAttenteId = 12;
    private const int ClientDeLAgenceId = 13;
    private const int AgentAutreAgenceId = 20;
    private const int Limite = 200;

    private static readonly RechercheEquipeAgence SansFiltre = new(null, null);

    [TestMethod]
    public async Task ListShouldOnlyReturnTheAgentsOfTheAgencyWithManagersFirst()
    {
        await using var context = await CreateSeededContextAsync();

        var membres = await new EquipeAgenceRepository(context).ListMembresAsync(AgenceId, SansFiltre, Limite, CancellationToken.None);

        // Le client rattaché à l'agence et l'agent d'une autre agence n'apparaissent jamais.
        CollectionAssert.AreEqual(
            new[] { GestionnaireId, AgentEnAttenteId, AgentId },
            membres.Select(m => m.Id).ToArray());
        Assert.AreEqual(RoleMembreEquipe.AgentGestionnaire, membres[0].Role);
        Assert.AreEqual(RoleMembreEquipe.AgentImmobilier, membres[2].Role);
        Assert.AreEqual("claire.renard@example.test", membres[2].Contact.Email);
        Assert.AreEqual("+32 4 220 58 72", membres[2].Contact.Telephone);
    }

    [TestMethod]
    public async Task ListShouldCountDraftAndPublishedPropertiesButNotWithdrawnOnes()
    {
        await using var context = await CreateSeededContextAsync();

        var membres = await new EquipeAgenceRepository(context).ListMembresAsync(AgenceId, SansFiltre, Limite, CancellationToken.None);

        Assert.AreEqual(2, membres.Single(m => m.Id == GestionnaireId).NombreBiens);
        Assert.AreEqual(1, membres.Single(m => m.Id == AgentId).NombreBiens);
        Assert.AreEqual(0, membres.Single(m => m.Id == AgentEnAttenteId).NombreBiens);
    }

    [TestMethod]
    public async Task StatusShouldFollowTheEmailConfirmationOfTheAccount()
    {
        await using var context = await CreateSeededContextAsync();

        var membres = await new EquipeAgenceRepository(context).ListMembresAsync(AgenceId, SansFiltre, Limite, CancellationToken.None);

        Assert.AreEqual(StatutMembreEquipe.Actif, membres.Single(m => m.Id == AgentId).Statut);
        Assert.AreEqual(StatutMembreEquipe.EnAttente, membres.Single(m => m.Id == AgentEnAttenteId).Statut);
    }

    [TestMethod]
    [DataRow("RENARD", AgentId)]
    [DataRow("claire ren", AgentId)]
    [DataRow("masset julien", AgentEnAttenteId)]
    [DataRow("NOAH.LAMBERT@", GestionnaireId)]
    public async Task SearchShouldMatchNameOrEmailIgnoringCase(string texte, int attendu)
    {
        await using var context = await CreateSeededContextAsync();

        var membres = await new EquipeAgenceRepository(context).ListMembresAsync(
            AgenceId, new RechercheEquipeAgence(texte, null), Limite, CancellationToken.None);

        CollectionAssert.AreEqual(new[] { attendu }, membres.Select(m => m.Id).ToArray());
    }

    [TestMethod]
    public async Task SearchShouldNeverReturnAnAgentOfAnotherAgency()
    {
        await using var context = await CreateSeededContextAsync();

        var membres = await new EquipeAgenceRepository(context).ListMembresAsync(
            AgenceId, new RechercheEquipeAgence("autre", null), Limite, CancellationToken.None);

        Assert.AreEqual(0, membres.Count);
    }

    [TestMethod]
    public async Task RoleFilterShouldSeparateManagersFromRealEstateAgents()
    {
        await using var context = await CreateSeededContextAsync();
        var repository = new EquipeAgenceRepository(context);

        var gestionnaires = await repository.ListMembresAsync(
            AgenceId, new RechercheEquipeAgence(null, RoleMembreEquipe.AgentGestionnaire), Limite, CancellationToken.None);
        var agents = await repository.ListMembresAsync(
            AgenceId, new RechercheEquipeAgence(null, RoleMembreEquipe.AgentImmobilier), Limite, CancellationToken.None);

        CollectionAssert.AreEqual(new[] { GestionnaireId }, gestionnaires.Select(m => m.Id).ToArray());
        CollectionAssert.AreEqual(new[] { AgentEnAttenteId, AgentId }, agents.Select(m => m.Id).ToArray());
    }

    [TestMethod]
    public async Task ListShouldRespectTheLimit()
    {
        await using var context = await CreateSeededContextAsync();

        var membres = await new EquipeAgenceRepository(context).ListMembresAsync(AgenceId, SansFiltre, 1, CancellationToken.None);

        Assert.AreEqual(1, membres.Count);
    }

    private static async Task<ApplicationDbContext> CreateSeededContextAsync()
    {
        var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        context.Roles.AddRange(
            new IdentityRole(RoleNames.AgentGestionnaire) { Id = "role-gestionnaire" },
            new IdentityRole(RoleNames.AgentImmobilier) { Id = "role-agent" },
            new IdentityRole(RoleNames.Client) { Id = "role-client" });

        // Le gestionnaire de démonstration a les deux rôles d'agent : il reste affiché comme gestionnaire.
        AddUser(context, new Membre(GestionnaireId, AgenceId, "Noah", "Lambert"), "role-agent", "role-gestionnaire");
        AddUser(context, new Membre(AgentId, AgenceId, "Claire", "Renard", "+32 4 220 58 72"), "role-agent");
        AddUser(context, new Membre(AgentEnAttenteId, AgenceId, "Julien", "Masset", EmailConfirme: false), "role-agent");
        AddUser(context, new Membre(ClientDeLAgenceId, AgenceId, "Emma", "Dubois"), "role-client");
        AddUser(context, new Membre(AgentAutreAgenceId, AutreAgenceId, "Autre", "Agent"), "role-agent", "role-gestionnaire");

        context.Biens.AddRange(
            Bien(100, GestionnaireId, StatutAnnonce.Publiee),
            Bien(101, GestionnaireId, StatutAnnonce.Brouillon),
            Bien(102, GestionnaireId, StatutAnnonce.Retiree),
            Bien(103, AgentId, StatutAnnonce.Publiee),
            Bien(104, AgentId, StatutAnnonce.RetireeParModeration),
            Bien(105, AgentAutreAgenceId, StatutAnnonce.Publiee));

        await context.SaveChangesAsync();
        return context;
    }

    private sealed record Membre(int Id, int AgenceId, string Prenom, string Nom, string? Telephone = null, bool EmailConfirme = true);

    private static void AddUser(ApplicationDbContext context, Membre membre, params string[] roleIds)
    {
        string identityUserId = $"user-{membre.Id}";
        context.Users.Add(new ApplicationUser
        {
            Id = identityUserId,
            Email = $"{membre.Prenom}.{membre.Nom}@example.test".ToLowerInvariant(),
            EmailConfirmed = membre.EmailConfirme,
        });
        context.Utilisateurs.Add(new UtilisateurEntity
        {
            Id = membre.Id,
            Prenom = membre.Prenom,
            Nom = membre.Nom,
            IdentityUserId = identityUserId,
            Telephone = membre.Telephone,
            AgenceId = membre.AgenceId,
        });
        context.UserRoles.AddRange(roleIds.Select(roleId => new IdentityUserRole<string> { UserId = identityUserId, RoleId = roleId }));
    }

    private static BienEntity Bien(int id, int annonceurId, StatutAnnonce statut) => new()
    {
        Id = id,
        Titre = $"Bien {id}",
        AnnonceurId = annonceurId,
        StatutPublication = statut,
    };
}
