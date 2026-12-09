using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

/// <summary>Accès admin et gestion des administrateurs côté base (UC35).</summary>
[TestClass]
public sealed class AdministrateurRepositoryTest
{
    private const string Admin1Identity = "id-admin-1";
    private const string Admin2Identity = "id-admin-2";
    private const string ClientIdentity = "id-client";
    private const string AgentIdentity = "id-agent";
    private const string NotaireIdentity = "id-notaire";

    [TestMethod]
    public async Task AdminAccesShouldReturnOnlyActiveAdministrators()
    {
        await using var db = await CreateSeededContextAsync();
        var repo = new AdminAccesRepository(db);

        var admin = await repo.FindAccesAsync(Admin1Identity, CancellationToken.None);
        var client = await repo.FindAccesAsync(ClientIdentity, CancellationToken.None);
        var agent = await repo.FindAccesAsync(AgentIdentity, CancellationToken.None);

        Assert.IsNotNull(admin);
        Assert.AreEqual("Camille", admin.Prenom);
        Assert.IsNull(client);
        Assert.IsNull(agent);
    }

    [TestMethod]
    public async Task ListShouldReturnCurrentAdminFirstWithSearchAndPagination()
    {
        await using var db = await CreateSeededContextAsync();
        var repo = new AdministrateurRepository(db);

        var page1 = await repo.ListAsync(new RechercheAdministrateurs(null, 1, 1), Admin2Identity, CancellationToken.None);
        Assert.AreEqual(2, page1.Total);
        Assert.AreEqual(2, page1.TotalPages);
        Assert.AreEqual(1, page1.Elements.Count);
        Assert.AreEqual(Admin2Identity, page1.Elements[0].IdentityUserId);

        var filtered = await repo.ListAsync(new RechercheAdministrateurs("CAMILLE", 1, 20), Admin2Identity, CancellationToken.None);
        Assert.AreEqual(1, filtered.Total);
        Assert.AreEqual("camille@example.test", filtered.Elements[0].Email);
        Assert.IsNotNull(filtered.Elements[0].DateAttribution);
    }

    [TestMethod]
    public async Task SearchCandidatsShouldMarkEligibilityAccordingToRole()
    {
        await using var db = await CreateSeededContextAsync();
        var repo = new AdministrateurRepository(db);

        var candidats = await repo.SearchCandidatsAsync("@example.test", 10, CancellationToken.None);

        var client = candidats.Single(c => c.Email == "emma@example.test");
        Assert.IsTrue(client.EstEligible);
        Assert.IsNull(client.RaisonIneligibilite);

        var agent = candidats.Single(c => c.Email == "noah@example.test");
        Assert.IsFalse(agent.EstEligible);
        Assert.AreEqual(RaisonIneligibiliteAdmin.RoleProfessionnelExistant, agent.RaisonIneligibilite);

        var notaire = candidats.Single(c => c.Email == "alice@example.test");
        Assert.IsFalse(notaire.EstEligible);
        Assert.AreEqual(RaisonIneligibiliteAdmin.RoleProfessionnelExistant, notaire.RaisonIneligibilite);

        var admin = candidats.Single(c => c.Email == "camille@example.test");
        Assert.IsFalse(admin.EstEligible);
        Assert.AreEqual(RaisonIneligibiliteAdmin.DejaAdministrateur, admin.RaisonIneligibilite);
    }

    [TestMethod]
    public async Task AttribuerDroitsShouldGrantToClientAndRefuseProfessionalAndExistingAdmin()
    {
        await using var db = await CreateSeededContextAsync();
        var repo = new AdministrateurRepository(db);
        var date = new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

        var (resPro, _) = await repo.AttribuerDroitsAsync(4, date, CancellationToken.None);
        Assert.AreEqual(ResultatAttributionAdmin.RoleProfessionnelExistant, resPro);

        var (resAlready, _) = await repo.AttribuerDroitsAsync(1, date, CancellationToken.None);
        Assert.AreEqual(ResultatAttributionAdmin.DejaAdministrateur, resAlready);

        var (resOk, compte) = await repo.AttribuerDroitsAsync(3, date, CancellationToken.None);
        Assert.AreEqual(ResultatAttributionAdmin.Attribue, resOk);
        Assert.IsNotNull(compte);
        Assert.AreEqual(date, compte.DateAttribution);
        Assert.IsTrue(await db.UserClaims.AnyAsync(c =>
            c.UserId == ClientIdentity && c.ClaimType == AdminClaimTypes.DateAttributionAdmin));
    }

    [TestMethod]
    public async Task RetirerDroitsShouldKeepAccountAndRefuseLastAdmin()
    {
        await using var db = await CreateSeededContextAsync();
        var repo = new AdministrateurRepository(db);

        // Retrait d'un des 2 admins : autorisé, le compte garde le rôle Client.
        var (resFirst, _) = await repo.RetirerDroitsAsync(2, CancellationToken.None);
        Assert.AreEqual(ResultatRetraitAdmin.Retire, resFirst);

        // Retrait déjà effectué : conflit NonAdministrateur.
        var (resAgain, _) = await repo.RetirerDroitsAsync(2, CancellationToken.None);
        Assert.AreEqual(ResultatRetraitAdmin.NonAdministrateur, resAgain);

        // Le compte conservé possède toujours le rôle Client.
        var clientRoleId = await db.Roles.Where(r => r.Name == RoleNames.Client).Select(r => r.Id).SingleAsync();
        Assert.IsTrue(await db.UserRoles.AnyAsync(ur => ur.UserId == Admin2Identity && ur.RoleId == clientRoleId));

        // Dernier administrateur : refusé.
        var (resLast, _) = await repo.RetirerDroitsAsync(1, CancellationToken.None);
        Assert.AreEqual(ResultatRetraitAdmin.DernierAdministrateur, resLast);
    }

    private static async Task<ApplicationDbContext> CreateSeededContextAsync()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new ApplicationDbContext(options);

        db.Roles.AddRange(
            new IdentityRole { Id = "r-admin", Name = RoleNames.Administrateur, NormalizedName = RoleNames.Administrateur.ToUpperInvariant() },
            new IdentityRole { Id = "r-client", Name = RoleNames.Client, NormalizedName = RoleNames.Client.ToUpperInvariant() },
            new IdentityRole { Id = "r-agent", Name = RoleNames.AgentImmobilier, NormalizedName = RoleNames.AgentImmobilier.ToUpperInvariant() },
            new IdentityRole { Id = "r-notaire", Name = RoleNames.Notaire, NormalizedName = RoleNames.Notaire.ToUpperInvariant() });

        db.Users.AddRange(
            new ApplicationUser { Id = Admin1Identity, Email = "camille@example.test", NormalizedEmail = "CAMILLE@EXAMPLE.TEST", EmailConfirmed = true },
            new ApplicationUser { Id = Admin2Identity, Email = "thomas@example.test", NormalizedEmail = "THOMAS@EXAMPLE.TEST", EmailConfirmed = true },
            new ApplicationUser { Id = ClientIdentity, Email = "emma@example.test", NormalizedEmail = "EMMA@EXAMPLE.TEST", EmailConfirmed = true },
            new ApplicationUser { Id = AgentIdentity, Email = "noah@example.test", NormalizedEmail = "NOAH@EXAMPLE.TEST", EmailConfirmed = true },
            new ApplicationUser { Id = NotaireIdentity, Email = "alice@example.test", NormalizedEmail = "ALICE@EXAMPLE.TEST", EmailConfirmed = true });

        db.Utilisateurs.AddRange(
            new UtilisateurEntity { Id = 1, IdentityUserId = Admin1Identity, Prenom = "Camille", Nom = "Moreau" },
            new UtilisateurEntity { Id = 2, IdentityUserId = Admin2Identity, Prenom = "Thomas", Nom = "Lambert" },
            new UtilisateurEntity { Id = 3, IdentityUserId = ClientIdentity, Prenom = "Emma", Nom = "Dubois" },
            new UtilisateurEntity { Id = 4, IdentityUserId = AgentIdentity, Prenom = "Noah", Nom = "Dupont" },
            new UtilisateurEntity { Id = 5, IdentityUserId = NotaireIdentity, Prenom = "Alice", Nom = "Martin" });

        db.UserRoles.AddRange(
            new IdentityUserRole<string> { UserId = Admin1Identity, RoleId = "r-admin" },
            new IdentityUserRole<string> { UserId = Admin2Identity, RoleId = "r-admin" },
            new IdentityUserRole<string> { UserId = ClientIdentity, RoleId = "r-client" },
            new IdentityUserRole<string> { UserId = AgentIdentity, RoleId = "r-agent" },
            new IdentityUserRole<string> { UserId = NotaireIdentity, RoleId = "r-notaire" });

        db.UserClaims.Add(new IdentityUserClaim<string>
        {
            UserId = Admin1Identity,
            ClaimType = AdminClaimTypes.DateAttributionAdmin,
            ClaimValue = "2026-09-10T08:00:00.0000000+00:00",
        });

        await db.SaveChangesAsync();
        return db;
    }
}
