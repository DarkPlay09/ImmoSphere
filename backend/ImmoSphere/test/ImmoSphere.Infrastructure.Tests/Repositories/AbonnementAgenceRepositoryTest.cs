using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

/// <summary>Abonnement d'une agence (UC26, US 26.7) : souscription active d'un membre, annonces publiées et agents.</summary>
[TestClass]
public sealed class AbonnementAgenceRepositoryTest
{
    private const int AgenceId = 1;
    private const int AutreAgenceId = 2;
    private const int GestionnaireId = 10;
    private const int AgentId = 11;
    private const int ClientDeLAgenceId = 12;
    private const int AgentAutreAgenceId = 20;
    private const int StatutActifId = 1;
    private const int StatutExpireId = 2;
    private const int StatutAnnuleId = 3;
    private static readonly DateOnly Aujourdhui = new(2026, 12, 4);

    [TestMethod]
    public async Task ActiveSubscriptionOfAMemberEndingLastShouldBeTheAgencysOne()
    {
        await using var context = await CreateSeededContextAsync();

        var souscription = await new AbonnementAgenceRepository(context)
            .FindSouscriptionActiveAsync(AgenceId, Aujourdhui, CancellationToken.None);

        // L'expirée, la terminée hier et celle de l'autre agence sont ignorées.
        Assert.AreEqual(
            new SouscriptionAgence("Premium (démo)", 30, new DateOnly(2026, 11, 4), new DateOnly(2027, 11, 4), StatutSouscriptionAgence.Actif, 2),
            souscription);
    }

    [TestMethod]
    public async Task AgencyWithoutActiveSubscriptionShouldGetNull()
    {
        await using var context = await CreateSeededContextAsync();

        var souscription = await new AbonnementAgenceRepository(context)
            .FindSouscriptionActiveAsync(AgenceId, new DateOnly(2028, 1, 1), CancellationToken.None);

        Assert.IsNull(souscription);
    }

    [TestMethod]
    public async Task CapacitiesShouldCountPublishedListingsOfMembersAndAgentsOnly()
    {
        await using var context = await CreateSeededContextAsync();

        var capacites = await new AbonnementAgenceRepository(context).GetCapacitesAsync(AgenceId, CancellationToken.None);

        // Brouillon, annonce retirée et annonce de l'autre agence exclus ; le client rattaché n'est pas un agent.
        Assert.AreEqual(new CapacitesAgence(AnnoncesPubliees: 2, Agents: 2), capacites);
    }

    [TestMethod]
    public async Task CancelShouldMarkSelectedActiveSubscriptionCancelledWithoutTouchingOtherAgencyOrListings()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new AbonnementAgenceRepository(context);

        var resultat = await repo.ResilierSouscriptionActiveAsync(AgenceId, Aujourdhui, CancellationToken.None);

        Assert.AreEqual(ResultatResiliationSouscription.Resiliee, resultat);
        Assert.AreEqual(StatutAnnuleId, (await context.Souscriptions.FindAsync(1))!.StatutSouscriptionId);
        Assert.AreEqual(StatutActifId, (await context.Souscriptions.FindAsync(5))!.StatutSouscriptionId);
        // Aucune annonce publiée n'est supprimée ni dépubliée.
        Assert.AreEqual(2, await context.Biens.CountAsync(b => b.StatutPublication == StatutAnnonce.Publiee && b.Annonceur.AgenceId == AgenceId));
    }

    [TestMethod]
    public async Task CancelWhenOnlyCancelledSubscriptionRemainsShouldReportAlreadyCancelled()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new AbonnementAgenceRepository(context);

        Assert.AreEqual(ResultatResiliationSouscription.Resiliee, await repo.ResilierSouscriptionActiveAsync(AgenceId, Aujourdhui, CancellationToken.None));
        Assert.AreEqual(ResultatResiliationSouscription.Resiliee, await repo.ResilierSouscriptionActiveAsync(AgenceId, Aujourdhui, CancellationToken.None));
        Assert.AreEqual(ResultatResiliationSouscription.DejaResiliee, await repo.ResilierSouscriptionActiveAsync(AgenceId, Aujourdhui, CancellationToken.None));

        var resiliee = await repo.FindSouscriptionResilieeAsync(AgenceId, Aujourdhui, CancellationToken.None);
        Assert.IsNotNull(resiliee);
        Assert.AreEqual(StatutSouscriptionAgence.Resilie, resiliee.Statut);
        Assert.AreEqual("Premium (démo)", resiliee.NomFormule);
    }

    [TestMethod]
    public async Task GetFormulesShouldReturnAllDatabasePlans()
    {
        await using var context = await CreateSeededContextAsync();

        var formules = await new AbonnementAgenceRepository(context).GetFormulesAsync(CancellationToken.None);

        Assert.AreEqual(2, formules.Count);
        Assert.AreEqual(new FormuleAbonnement(1, "Découverte (démo)", 30), formules[0]);
        Assert.AreEqual(new FormuleAbonnement(2, "Premium (démo)", 30), formules[1]);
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
        AddUser(context, GestionnaireId, AgenceId, "role-gestionnaire");
        AddUser(context, AgentId, AgenceId, "role-agent");
        AddUser(context, ClientDeLAgenceId, AgenceId, "role-client");
        AddUser(context, AgentAutreAgenceId, AutreAgenceId, "role-agent");

        context.StatutsSouscription.AddRange(
            new StatutSouscriptionEntity { Id = StatutActifId, Libelle = "Actif" },
            new StatutSouscriptionEntity { Id = StatutExpireId, Libelle = "Expiré" },
            new StatutSouscriptionEntity { Id = StatutAnnuleId, Libelle = "Annulé" });
        context.Abonnements.AddRange(
            new AbonnementEntity { Id = 1, Nom = "Découverte (démo)", Duree = 30 },
            new AbonnementEntity { Id = 2, Nom = "Premium (démo)", Duree = 30 });
        context.Souscriptions.AddRange(
            Souscription(1, GestionnaireId, 2, StatutActifId, new DateOnly(2026, 11, 4), new DateOnly(2027, 11, 4)),
            Souscription(2, AgentId, 1, StatutActifId, new DateOnly(2026, 11, 1), new DateOnly(2026, 12, 31)),
            Souscription(3, AgentId, 1, StatutExpireId, new DateOnly(2026, 1, 1), new DateOnly(2030, 1, 1)),
            Souscription(4, GestionnaireId, 1, StatutActifId, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 3)),
            Souscription(5, AgentAutreAgenceId, 1, StatutActifId, null, new DateOnly(2031, 1, 1)));

        context.Biens.AddRange(
            Bien(100, GestionnaireId, StatutAnnonce.Publiee),
            Bien(101, AgentId, StatutAnnonce.Publiee),
            Bien(102, AgentId, StatutAnnonce.Brouillon),
            Bien(103, GestionnaireId, StatutAnnonce.Retiree),
            Bien(104, AgentAutreAgenceId, StatutAnnonce.Publiee));

        await context.SaveChangesAsync();
        return context;
    }

    private static void AddUser(ApplicationDbContext context, int id, int agenceId, string roleId)
    {
        string identityUserId = $"user-{id}";
        context.Users.Add(new ApplicationUser { Id = identityUserId, Email = $"user{id}@example.test" });
        context.Utilisateurs.Add(new UtilisateurEntity
        {
            Id = id,
            Prenom = $"Prénom {id}",
            Nom = $"Nom {id}",
            IdentityUserId = identityUserId,
            AgenceId = agenceId,
        });
        context.UserRoles.Add(new IdentityUserRole<string> { UserId = identityUserId, RoleId = roleId });
    }

    private static SouscriptionEntity Souscription(int id, int utilisateurId, int abonnementId, int statutId, DateOnly? debut, DateOnly? fin) => new()
    {
        Id = id,
        UtilisateurId = utilisateurId,
        AbonnementId = abonnementId,
        StatutSouscriptionId = statutId,
        DateDebut = debut,
        DateFin = fin,
    };

    private static BienEntity Bien(int id, int annonceurId, StatutAnnonce statut) => new()
    {
        Id = id,
        Titre = $"Bien {id}",
        AnnonceurId = annonceurId,
        StatutPublication = statut,
    };
}
