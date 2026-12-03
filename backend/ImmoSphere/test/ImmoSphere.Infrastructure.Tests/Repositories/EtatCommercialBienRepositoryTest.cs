using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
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
        context.Biens.AddRange(
            Listing(11, 7, StatutAnnonce.Brouillon),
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
