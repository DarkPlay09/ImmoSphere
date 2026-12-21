using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

/// <summary>Vérifie la révocation immédiate en base du rôle gestionnaire tout en conservant le rôle agent et l'agence (N4).</summary>
[TestClass]
public sealed class RetraitRoleGestionnaireRepositoryTest
{
    [TestMethod]
    public async Task RetirerRoleGestionnaireRevokesManagerRightsImmediatelyAndKeepsAgentAndListings()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new ApplicationDbContext(options);

        db.Roles.AddRange(
            new IdentityRole(RoleNames.AgentGestionnaire) { Id = "r-manager" },
            new IdentityRole(RoleNames.AgentImmobilier) { Id = "r-agent" });

        db.Agences.Add(new AgenceEntity { Id = 1, Nom = "Immo Meuse" });
        db.Users.AddRange(
            new ApplicationUser { Id = "id-m1", Email = "m1@test.be", EmailConfirmed = true },
            new ApplicationUser { Id = "id-m2", Email = "m2@test.be", EmailConfirmed = true });
        db.Utilisateurs.AddRange(
            new UtilisateurEntity { Id = 10, IdentityUserId = "id-m1", Prenom = "Alex", Nom = "Un", AgenceId = 1 },
            new UtilisateurEntity { Id = 11, IdentityUserId = "id-m2", Prenom = "Julie", Nom = "Deux", AgenceId = 1 });

        // m2 n'a que le rôle AgentGestionnaire initialement : le retrait doit lui assurer AgentImmobilier.
        db.UserRoles.AddRange(
            new IdentityUserRole<string> { UserId = "id-m1", RoleId = "r-manager" },
            new IdentityUserRole<string> { UserId = "id-m1", RoleId = "r-agent" },
            new IdentityUserRole<string> { UserId = "id-m2", RoleId = "r-manager" });

        db.AgencesAdministrateurs.Add(new AgenceAdministrateurEntity { AgenceId = 1, UtilisateurId = 11 });
        db.Biens.Add(new BienEntity { Id = 100, AnnonceurId = 11, Titre = "Bien de Julie", StatutPublication = StatutAnnonce.Publiee });
        await db.SaveChangesAsync();

        var repo = new RetraitRoleGestionnaireRepository(db);
        var gestionRepo = new GestionAgenceRepository(db);

        // Avant retrait : m2 est bien reconnu gestionnaire en base.
        var avant = await gestionRepo.FindGestionnaireAsync("id-m2", CancellationToken.None);
        Assert.IsTrue(avant?.EstGestionnaire);

        bool ok = await repo.RetirerRoleGestionnaireAsync(11, 1, CancellationToken.None);
        Assert.IsTrue(ok);

        // Immédiatement après : m2 perd les droits de gestionnaire en base, garde AgentImmobilier, AgenceId et son bien.
        var apres = await gestionRepo.FindGestionnaireAsync("id-m2", CancellationToken.None);
        Assert.IsNotNull(apres);
        Assert.IsFalse(apres.EstGestionnaire);
        Assert.AreEqual(1, apres.AgenceId);
        Assert.IsTrue(await db.UserRoles.AnyAsync(ur => ur.UserId == "id-m2" && ur.RoleId == "r-agent"));
        Assert.IsFalse(await db.UserRoles.AnyAsync(ur => ur.UserId == "id-m2" && ur.RoleId == "r-manager"));
        Assert.IsFalse(await db.AgencesAdministrateurs.AnyAsync(a => a.AgenceId == 1 && a.UtilisateurId == 11));
        Assert.AreEqual(11, (await db.Biens.SingleAsync(b => b.Id == 100)).AnnonceurId);

        // Le dernier gestionnaire restant (m1) ne peut plus être rétrogradé.
        bool second = await repo.RetirerRoleGestionnaireAsync(10, 1, CancellationToken.None);
        Assert.IsFalse(second);
    }
}
