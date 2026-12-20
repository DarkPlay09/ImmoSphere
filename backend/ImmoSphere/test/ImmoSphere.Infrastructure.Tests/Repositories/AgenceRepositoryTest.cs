using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class AgenceRepositoryTest
{
    [TestMethod]
    public async Task ExistsShouldBeTrueForAnExistingAgence()
    {
        await using var context = CreateContext();
        context.Agences.Add(new AgenceEntity { Id = 33, Nom = "Uccle Patrimoine" });
        await context.SaveChangesAsync();

        Assert.IsTrue(await new AgenceRepository(context).ExistsAsync(33));
    }

    [TestMethod]
    public async Task ExistsShouldBeFalseForAnUnknownAgence()
    {
        await using var context = CreateContext();
        context.Agences.Add(new AgenceEntity { Id = 33, Nom = "Uccle Patrimoine" });
        await context.SaveChangesAsync();

        Assert.IsFalse(await new AgenceRepository(context).ExistsAsync(999));
    }

    [TestMethod]
    public async Task FindByIdShouldReturnSixMostRecentSoldPropertiesOfTheAgencyOnly()
    {
        await using var context = CreateContext();
        context.Agences.AddRange(
            new AgenceEntity { Id = 1, Nom = "Immo Meuse" },
            new AgenceEntity { Id = 2, Nom = "Autre Agence" });
        context.Utilisateurs.AddRange(
            new UtilisateurEntity { Id = 10, AgenceId = 1, IdentityUserId = "u-10", Prenom = "Noah", Nom = "Lambert" },
            new UtilisateurEntity { Id = 20, AgenceId = 2, IdentityUserId = "u-20", Prenom = "Paul", Nom = "Martin" });
        context.TypesBien.AddRange(
            new TypeBienEntity { Id = 1, Libelle = "Maison" },
            new TypeBienEntity { Id = 2, Libelle = "Appartement" });
        context.TypesTransaction.Add(new TypeTransactionEntity { Id = 1, Libelle = "Vente" });
        context.EtatsVente.AddRange(
            new EtatVenteEntity { Id = 1, Libelle = EtatsCommerciauxBien.Disponible },
            new EtatVenteEntity { Id = 2, Libelle = EtatsCommerciauxBien.Vendu });

        var baseDate = new DateTime(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);
        for (int i = 1; i <= 7; i++)
        {
            context.Biens.Add(new BienEntity
            {
                Id = 100 + i,
                Titre = $"Bien vendu {i}",
                Rue = "Rue Secrète",
                Numero = "99",
                Localite = "Liège",
                Prix = 300_000m,
                AnnonceurId = 10,
                TypeBienId = i % 2 == 0 ? 2 : 1,
                TypeTransactionId = 1,
                StatutPublication = StatutAnnonce.Publiee,
                EtatVenteId = 2,
                EtatCommercialModifieLeUtc = baseDate.AddDays(i),
            });
        }

        // Bien disponible (exclu), brouillon vendu (exclu), bien vendu d'une autre agence (exclu).
        context.Biens.AddRange(
            new BienEntity { Id = 201, Titre = "Disponible", Localite = "Liège", AnnonceurId = 10, TypeBienId = 1, TypeTransactionId = 1, StatutPublication = StatutAnnonce.Publiee, EtatVenteId = 1 },
            new BienEntity { Id = 202, Titre = "Brouillon", Localite = "Liège", AnnonceurId = 10, TypeBienId = 1, TypeTransactionId = 1, StatutPublication = StatutAnnonce.Brouillon, EtatVenteId = 2, EtatCommercialModifieLeUtc = baseDate.AddDays(20) },
            new BienEntity { Id = 203, Titre = "Autre agence", Localite = "Namur", AnnonceurId = 20, TypeBienId = 1, TypeTransactionId = 1, StatutPublication = StatutAnnonce.Publiee, EtatVenteId = 2, EtatCommercialModifieLeUtc = baseDate.AddDays(30) });

        context.Images.AddRange(
            new ImageEntity { Id = 1, BienId = 107, Ordre = 2, Chemin = "/img/second.jpg" },
            new ImageEntity { Id = 2, BienId = 107, Ordre = 1, Chemin = "/img/first.jpg" });
        await context.SaveChangesAsync();

        var agence = await new AgenceRepository(context).FindByIdAsync(1);

        Assert.IsNotNull(agence);
        Assert.AreEqual(6, agence.BiensVendusRecents.Count);
        CollectionAssert.AreEqual(new[] { 107, 106, 105, 104, 103, 102 }, agence.BiensVendusRecents.Select(b => b.Id).ToArray());
        Assert.AreEqual("/img/first.jpg", agence.BiensVendusRecents[0].ImagePrincipale);
        Assert.AreEqual("Maison", agence.BiensVendusRecents[0].TypeBien);
        Assert.AreEqual("Liège", agence.BiensVendusRecents[0].Localite);
    }

    [TestMethod]
    public async Task FindByIdShouldReturnEmptySoldPropertiesWhenAgencyHasNone()
    {
        await using var context = CreateContext();
        context.Agences.Add(new AgenceEntity { Id = 5, Nom = "Agence Sans Vente" });
        await context.SaveChangesAsync();

        var agence = await new AgenceRepository(context).FindByIdAsync(5);

        Assert.IsNotNull(agence);
        Assert.AreEqual(0, agence.BiensVendusRecents.Count);
    }

    [TestMethod]
    public async Task FindByIdShouldExposeProfileSpecialtiesAsFallbackWhenSpecificationsAreEmpty()
    {
        await using var context = CreateContext();
        context.Agences.Add(new AgenceEntity
        {
            Id = 6,
            Nom = "Immo Profil",
            Perimetres = ["Liège", "Seraing"],
            Typologies = ["APPARTEMENTS", "MAISONS_DE_MAITRE"],
            Services = ["VENTE", "LOCATION"],
            Langues = ["fr", "en", "es"],
        });
        await context.SaveChangesAsync();

        var agence = await new AgenceRepository(context).FindByIdAsync(6);

        Assert.IsNotNull(agence);
        Assert.AreEqual("Liège, Seraing", agence.Specifications.Zone);
        Assert.AreEqual("APPARTEMENTS, MAISONS_DE_MAITRE", agence.Specifications.TypesBiens);
        Assert.AreEqual("VENTE, LOCATION", agence.Specifications.PolesTransaction);
        CollectionAssert.AreEqual(
            new[] { "fr", "en", "es" },
            agence.Specifications.Langues.Select(l => l.Code).ToArray());
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }
}
