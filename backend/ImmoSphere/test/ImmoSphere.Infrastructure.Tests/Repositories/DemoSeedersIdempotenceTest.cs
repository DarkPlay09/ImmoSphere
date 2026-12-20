using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Persistence.Seeders;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class DemoSeedersIdempotenceTest
{
    [TestMethod]
    public async Task DemoSeedersPopulateAllProfilesAndAreIdempotent()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new ApplicationDbContext(options);

        db.Provinces.AddRange(
            new ProvinceEntity { Id = 1, Libelle = "Liège" },
            new ProvinceEntity { Id = 2, Libelle = "Hainaut" });
        db.TypesBien.AddRange(
            new TypeBienEntity { Id = 1, Libelle = "Maison" },
            new TypeBienEntity { Id = 2, Libelle = "Appartement" });
        db.TypesTransaction.AddRange(
            new TypeTransactionEntity { Id = 1, Libelle = "Vendre" },
            new TypeTransactionEntity { Id = 2, Libelle = "Louer" });
        db.EtatsVente.Add(new EtatVenteEntity { Id = 1, Libelle = EtatsCommerciauxBien.Disponible });
        db.StatutsDisponibilite.Add(new StatutDisponibiliteEntity { Id = 1, Libelle = StatutsDisponibilite.Libre });
        db.NotaryAssociationStatuses.AddRange(
            new NotaryAssociationStatusEntity { Id = NotaryAssociationStatuses.Pending, Libelle = "Demandé" },
            new NotaryAssociationStatusEntity { Id = NotaryAssociationStatuses.Accepted, Libelle = "Accepté" });

        db.Agences.AddRange(
            new AgenceEntity { Id = 1, Nom = "Immo Meuse (démo)" },
            new AgenceEntity { Id = 2, Nom = "Habitat Mosan (démo)" });

        var emails = new[]
        {
            "agent.demo@example.test",
            "agent2.demo@example.test",
            "agent3.demo@example.test",
            "agent4.demo@example.test",
            "client.demo@example.test",
            "john.doe@gmail.com",
            "proprietaire.demo@example.test",
            "notaire.liege@example.test",
            "notaire.namur@example.test",
            "notaire.mons@example.test",
        };

        for (int i = 0; i < emails.Length; i++)
        {
            string identityId = $"id-{i + 1}";
            db.Users.Add(new ApplicationUser { Id = identityId, Email = emails[i], EmailConfirmed = true });
            db.Utilisateurs.Add(new UtilisateurEntity
            {
                Id = i + 1,
                IdentityUserId = identityId,
                Prenom = "Prenom",
                Nom = $"Nom{i + 1}",
                AgenceId = i < 3 ? 1 : null,
            });
        }

        db.Notaries.AddRange(
            new NotaryEntity { UserId = 8, IsVerified = false },
            new NotaryEntity { UserId = 9, IsVerified = false, VerificationRequestId = Guid.NewGuid() },
            new NotaryEntity { UserId = 10, IsVerified = false });

        // Un bien sans image et un bien du propriétaire.
        db.Biens.AddRange(
            new BienEntity
            {
                Id = 1,
                AnnonceurId = 1,
                TypeBienId = 1,
                TypeTransactionId = 1,
                Titre = "Terrain sans image",
                StatutPublication = StatutAnnonce.Publiee,
            },
            new BienEntity
            {
                Id = 2,
                AnnonceurId = 7,
                TypeBienId = 1,
                TypeTransactionId = 1,
                Titre = "Maison propriétaire",
                StatutPublication = StatutAnnonce.Publiee,
            });
        await db.SaveChangesAsync();

        // Exécution 1
        await DemoProfilesEnrichmentSeeder.SeedAsync(db);
        await DemoClientNotaryActivitySeeder.SeedAsync(db);

        int biensAfterFirst = await db.Biens.CountAsync();
        int imagesAfterFirst = await db.Images.CountAsync();
        int favorisAfterFirst = await db.Favoris.CountAsync();
        int associationsAfterFirst = await db.NotaryAssociations.CountAsync();
        int avisAfterFirst = await db.Avis.CountAsync();
        int reponsesAfterFirst = await db.ReponsesAvis.CountAsync();
        int disposAfterFirst = await db.Disponibilites.CountAsync();

        // Vérifie les règles métier M5
        Assert.IsTrue(await db.Biens.AllAsync(b => b.Images.Any()), "Chaque bien doit avoir au moins une image.");
        Assert.IsTrue(await db.Biens.AnyAsync(b => b.StatutPublication == StatutAnnonce.Retiree));
        Assert.IsTrue(await db.Utilisateurs.Where(u => u.Id <= 4).AllAsync(u =>
            !string.IsNullOrWhiteSpace(u.Telephone)
            && !string.IsNullOrWhiteSpace(u.NumeroEntreprise)
            && !string.IsNullOrWhiteSpace(u.NumeroAgrement)));
        Assert.IsTrue((await db.Notaries.SingleAsync(n => n.UserId == 8)).IsVerified);
        Assert.IsFalse((await db.Notaries.SingleAsync(n => n.UserId == 9)).IsVerified);
        Assert.IsTrue((await db.Notaries.SingleAsync(n => n.UserId == 10)).IsVerified);
        Assert.IsTrue(favorisAfterFirst >= 3);
        Assert.IsTrue(associationsAfterFirst >= 3);
        Assert.IsTrue(avisAfterFirst >= 2);
        Assert.AreEqual(1, reponsesAfterFirst);
        Assert.AreEqual(1, disposAfterFirst);

        // Exécution 2 (idempotence)
        await DemoProfilesEnrichmentSeeder.SeedAsync(db);
        await DemoClientNotaryActivitySeeder.SeedAsync(db);

        Assert.AreEqual(biensAfterFirst, await db.Biens.CountAsync());
        Assert.AreEqual(imagesAfterFirst, await db.Images.CountAsync());
        Assert.AreEqual(favorisAfterFirst, await db.Favoris.CountAsync());
        Assert.AreEqual(associationsAfterFirst, await db.NotaryAssociations.CountAsync());
        Assert.AreEqual(avisAfterFirst, await db.Avis.CountAsync());
        Assert.AreEqual(reponsesAfterFirst, await db.ReponsesAvis.CountAsync());
        Assert.AreEqual(disposAfterFirst, await db.Disponibilites.CountAsync());
    }
}
