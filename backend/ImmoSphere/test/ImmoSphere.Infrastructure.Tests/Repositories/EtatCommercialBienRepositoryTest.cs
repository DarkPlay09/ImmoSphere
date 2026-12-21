using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class EtatCommercialBienRepositoryTest
{
    [TestMethod]
    public async Task ListerMesBiensShouldIncludeEveryOwnedPublicationStatus()
    {
        await using var context = CreateContext();
        context.Utilisateurs.AddRange(
            new UtilisateurEntity
            {
                Id = 7,
                IdentityUserId = "identity-owner"
            },
            new UtilisateurEntity
            {
                Id = 8,
                IdentityUserId = "identity-other"
            });
        context.TypesTransaction.Add(new TypeTransactionEntity
        {
            Id = 1,
            Libelle = "Vente"
        });
        var draftWithPhotos = Listing(11, 7, StatutAnnonce.Brouillon);
        draftWithPhotos.Images.Add(new ImageEntity
        {
            Id = 101,
            Chemin = "/uploads/biens/11/facade.jpg",
            Ordre = 2,
            TexteAlternatif = "Façade"
        });
        draftWithPhotos.Images.Add(new ImageEntity
        {
            Id = 102,
            Chemin = "/uploads/biens/11/salon.jpg",
            Ordre = 1,
            TexteAlternatif = "Salon"
        });
        context.Biens.AddRange(
            draftWithPhotos,
            Listing(12, 7, StatutAnnonce.Publiee),
            Listing(13, 7, StatutAnnonce.Retiree),
            Listing(14, 7, StatutAnnonce.RetireeParModeration),
            Listing(15, 8, StatutAnnonce.Publiee));
        await context.SaveChangesAsync();
        var repository = new EtatCommercialBienRepository(
            context,
            TimeProvider.System);

        IReadOnlyList<MesBiensEtatCommercialResume> listings =
            await repository.ListerMesBiensAsync("identity-owner");

        CollectionAssert.AreEquivalent(
            new[] { 11, 12, 13, 14 },
            listings.Select(listing => listing.Id).ToArray());
        Assert.AreEqual(
            "/uploads/biens/11/salon.jpg",
            listings.Single(listing => listing.Id == 11).ImagePrincipale);
        Assert.IsNull(listings.Single(listing => listing.Id == 12).ImagePrincipale);
    }

    [TestMethod]
    public async Task ConsulterShouldForbidSimpleAgentOnColleagueListingButAllowAgencyManager()
    {
        await using var context = CreateContext();
        context.Roles.AddRange(
            new IdentityRole(RoleNames.AgentGestionnaire) { Id = "role-manager" },
            new IdentityRole(RoleNames.AgentImmobilier) { Id = "role-agent" });
        context.Utilisateurs.AddRange(
            new UtilisateurEntity { Id = 10, IdentityUserId = "id-manager", AgenceId = 1 },
            new UtilisateurEntity { Id = 11, IdentityUserId = "id-agent-1", AgenceId = 1 },
            new UtilisateurEntity { Id = 12, IdentityUserId = "id-agent-2", AgenceId = 1 },
            new UtilisateurEntity { Id = 20, IdentityUserId = "id-other-manager", AgenceId = 2 });
        context.UserRoles.AddRange(
            new IdentityUserRole<string> { UserId = "id-manager", RoleId = "role-manager" },
            new IdentityUserRole<string> { UserId = "id-agent-1", RoleId = "role-agent" },
            new IdentityUserRole<string> { UserId = "id-agent-2", RoleId = "role-agent" },
            new IdentityUserRole<string> { UserId = "id-other-manager", RoleId = "role-manager" });
        context.TypesTransaction.Add(new TypeTransactionEntity { Id = 1, Libelle = "Vente" });
        context.Biens.Add(Listing(50, 12, StatutAnnonce.Publiee));
        await context.SaveChangesAsync();
        var repository = new EtatCommercialBienRepository(context, TimeProvider.System);

        var agentResult = await repository.ConsulterAsync("id-agent-1", 50);
        var managerResult = await repository.ConsulterAsync("id-manager", 50);
        var otherAgencyResult = await repository.ConsulterAsync("id-other-manager", 50);

        Assert.AreEqual(StatutChangementEtatBien.Interdit, agentResult.Statut);
        Assert.AreEqual(StatutChangementEtatBien.Consulte, managerResult.Statut);
        Assert.AreEqual(StatutChangementEtatBien.Interdit, otherAgencyResult.Statut);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static BienEntity Listing(
        int id,
        int ownerId,
        StatutAnnonce status)
    {
        return new BienEntity
        {
            Id = id,
            Titre = $"Bien {id}",
            AnnonceurId = ownerId,
            TypeBienId = 1,
            TypeTransactionId = 1,
            StatutPublication = status,
            DatePublication = status == StatutAnnonce.Publiee
                ? new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc)
                : null
        };
    }
}
