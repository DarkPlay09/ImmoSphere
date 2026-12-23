using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class BienRepositoryAdminEditTest
{
    [TestMethod]
    public async Task AdminCannotReadOrUpdateAnotherUsersListingButCanEditOwnListing()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new ApplicationDbContext(options);

        db.Roles.AddRange(
            new IdentityRole { Id = "r-admin", Name = RoleNames.Administrateur },
            new IdentityRole { Id = "r-client", Name = RoleNames.Client },
            new IdentityRole { Id = "r-notaire", Name = RoleNames.Notaire },
            new IdentityRole { Id = "r-agent", Name = RoleNames.AgentImmobilier },
            new IdentityRole { Id = "r-gestionnaire", Name = RoleNames.AgentGestionnaire });

        db.UserRoles.AddRange(
            new IdentityUserRole<string> { UserId = "admin-id", RoleId = "r-admin" },
            new IdentityUserRole<string> { UserId = "client-id", RoleId = "r-client" },
            new IdentityUserRole<string> { UserId = "notaire-id", RoleId = "r-notaire" },
            new IdentityUserRole<string> { UserId = "other-agent-id", RoleId = "r-agent" },
            new IdentityUserRole<string> { UserId = "other-manager-id", RoleId = "r-gestionnaire" });

        db.Agences.AddRange(
            new AgenceEntity { Id = 10, Nom = "Agence A" },
            new AgenceEntity { Id = 20, Nom = "Agence B" });

        db.Utilisateurs.AddRange(
            new UtilisateurEntity { Id = 1, IdentityUserId = "owner-agent-id", Prenom = "Noah", Nom = "Lambert", AgenceId = 10 },
            new UtilisateurEntity { Id = 2, IdentityUserId = "admin-id", Prenom = "Alex", Nom = "Admin" },
            new UtilisateurEntity { Id = 3, IdentityUserId = "client-id", Prenom = "Emma", Nom = "Client" },
            new UtilisateurEntity { Id = 4, IdentityUserId = "notaire-id", Prenom = "Alice", Nom = "Notaire" },
            new UtilisateurEntity { Id = 5, IdentityUserId = "other-agent-id", Prenom = "Paul", Nom = "Autre", AgenceId = 20 },
            new UtilisateurEntity { Id = 6, IdentityUserId = "other-manager-id", Prenom = "Marc", Nom = "AutreGest", AgenceId = 20 });

        db.TypesBien.Add(new TypeBienEntity { Id = 1, Libelle = "Maison" });
        db.TypesTransaction.Add(new TypeTransactionEntity { Id = 1, Libelle = "Vendre" });
        db.Biens.AddRange(
            new BienEntity
            {
                Id = 100,
                AnnonceurId = 1,
                TypeBienId = 1,
                TypeTransactionId = 1,
                Titre = "Maison initiale",
                StatutPublication = StatutAnnonce.Publiee
            },
            new BienEntity
            {
                Id = 101,
                AnnonceurId = 2,
                TypeBienId = 1,
                TypeTransactionId = 1,
                Titre = "Maison personnelle admin",
                StatutPublication = StatutAnnonce.Publiee
            });
        await db.SaveChangesAsync();

        var repository = new BienRepository(db, NullLogger<BienRepository>.Instance);

        var modification = new ModificationBrouillonBien
        {
            Titre = "Maison modifiée",
            TypeBienId = 1,
            TypeTransactionId = 1
        };

        // Administrateur, client, notaire, agent et gestionnaire d'une autre agence sont tous refusés (Interdit → 403).
        Assert.AreEqual(StatutModificationBrouillonBien.Interdit,
            await repository.UpdateDraftAsync("admin-id", 100, modification, CancellationToken.None));
        Assert.AreEqual(StatutModificationBrouillonBien.Interdit,
            await repository.UpdateDraftAsync("client-id", 100, modification, CancellationToken.None));
        Assert.AreEqual(StatutModificationBrouillonBien.Interdit,
            await repository.UpdateDraftAsync("notaire-id", 100, modification, CancellationToken.None));
        Assert.AreEqual(StatutModificationBrouillonBien.Interdit,
            await repository.UpdateDraftAsync("other-agent-id", 100, modification, CancellationToken.None));
        Assert.AreEqual(StatutModificationBrouillonBien.Interdit,
            await repository.UpdateDraftAsync("other-manager-id", 100, modification, CancellationToken.None));

        Assert.IsNull(await repository.GetDraftAsync("admin-id", 100, CancellationToken.None));

        var untouched = await db.Biens.AsNoTracking().SingleAsync(b => b.Id == 100);
        Assert.AreEqual("Maison initiale", untouched.Titre);

        // L'administrateur peut toujours consulter et modifier sa propre annonce (espace personnel).
        var ownDraft = await repository.GetDraftAsync("admin-id", 101, CancellationToken.None);
        Assert.IsNotNull(ownDraft);
        Assert.AreEqual("Maison personnelle admin", ownDraft.Titre);

        var ownUpdate = await repository.UpdateDraftAsync("admin-id", 101, modification, CancellationToken.None);
        Assert.AreEqual(StatutModificationBrouillonBien.Modifie, ownUpdate);

        var updatedOwn = await db.Biens.AsNoTracking().SingleAsync(b => b.Id == 101);
        Assert.AreEqual("Maison modifiée", updatedOwn.Titre);
    }
}
