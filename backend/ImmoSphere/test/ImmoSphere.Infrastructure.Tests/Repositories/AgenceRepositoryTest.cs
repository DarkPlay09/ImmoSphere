using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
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

    [TestMethod]
    public async Task FindByIdShouldReturnSixMostRecentAvailablePropertiesOnly()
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
        context.TypesTransaction.AddRange(
            new TypeTransactionEntity { Id = 1, Libelle = TypesTransactionBien.Vente },
            new TypeTransactionEntity { Id = 2, Libelle = TypesTransactionBien.Location });
        context.EtatsVente.AddRange(
            new EtatVenteEntity { Id = 1, Libelle = EtatsCommerciauxBien.Disponible },
            new EtatVenteEntity { Id = 2, Libelle = "À vendre" },
            new EtatVenteEntity { Id = 3, Libelle = "À louer" },
            new EtatVenteEntity { Id = 4, Libelle = EtatsCommerciauxBien.Vendu },
            new EtatVenteEntity { Id = 5, Libelle = EtatsCommerciauxBien.Loue },
            new EtatVenteEntity { Id = 6, Libelle = RegleAbonnementAgence.EtatVenteArchive });

        var baseDate = new DateTime(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);
        for (int i = 1; i <= 7; i++)
        {
            bool estLocation = i == 7;
            context.Biens.Add(new BienEntity
            {
                Id = 300 + i,
                Titre = $"Bien actif {i}",
                Localite = "Liège",
                CodePostal = "4000",
                Prix = estLocation ? 950m : 250_000m + i * 1000m,
                AnnonceurId = 10,
                TypeBienId = estLocation ? 2 : 1,
                TypeTransactionId = estLocation ? 2 : 1,
                StatutPublication = StatutAnnonce.Publiee,
                EtatVenteId = i switch { 1 => null, 2 => 2, 7 => 3, _ => 1 },
                DatePublication = baseDate.AddDays(i),
            });
        }

        // Exclusions : vendu, loué, archivé, brouillon, retiré, modéré, autre agence.
        context.Biens.AddRange(
            new BienEntity { Id = 401, Titre = "Vendu", Localite = "Liège", AnnonceurId = 10, TypeBienId = 1, TypeTransactionId = 1, StatutPublication = StatutAnnonce.Publiee, EtatVenteId = 4, DatePublication = baseDate.AddDays(20) },
            new BienEntity { Id = 402, Titre = "Loué", Localite = "Liège", AnnonceurId = 10, TypeBienId = 2, TypeTransactionId = 2, StatutPublication = StatutAnnonce.Publiee, EtatVenteId = 5, DatePublication = baseDate.AddDays(21) },
            new BienEntity { Id = 403, Titre = "Archivé", Localite = "Liège", AnnonceurId = 10, TypeBienId = 1, TypeTransactionId = 1, StatutPublication = StatutAnnonce.Publiee, EtatVenteId = 6, DatePublication = baseDate.AddDays(22) },
            new BienEntity { Id = 404, Titre = "Brouillon", Localite = "Liège", AnnonceurId = 10, TypeBienId = 1, TypeTransactionId = 1, StatutPublication = StatutAnnonce.Brouillon, EtatVenteId = 1, DatePublication = baseDate.AddDays(23) },
            new BienEntity { Id = 405, Titre = "Retiré", Localite = "Liège", AnnonceurId = 10, TypeBienId = 1, TypeTransactionId = 1, StatutPublication = StatutAnnonce.Retiree, EtatVenteId = 1, DatePublication = baseDate.AddDays(24) },
            new BienEntity { Id = 406, Titre = "Modéré", Localite = "Liège", AnnonceurId = 10, TypeBienId = 1, TypeTransactionId = 1, StatutPublication = StatutAnnonce.RetireeParModeration, EtatVenteId = 1, DatePublication = baseDate.AddDays(25) },
            new BienEntity { Id = 407, Titre = "Autre agence", Localite = "Namur", AnnonceurId = 20, TypeBienId = 1, TypeTransactionId = 1, StatutPublication = StatutAnnonce.Publiee, EtatVenteId = 1, DatePublication = baseDate.AddDays(26) });

        context.Images.AddRange(
            new ImageEntity { Id = 10, BienId = 307, Ordre = 2, Chemin = "/img/second.jpg" },
            new ImageEntity { Id = 11, BienId = 307, Ordre = 1, Chemin = "/img/first.jpg" });
        await context.SaveChangesAsync();

        var agence = await new AgenceRepository(context).FindByIdAsync(1);

        Assert.IsNotNull(agence);
        Assert.AreEqual(6, agence.BiensDisponibles.Count);
        CollectionAssert.AreEqual(new[] { 307, 306, 305, 304, 303, 302 }, agence.BiensDisponibles.Select(b => b.Id).ToArray());
        Assert.AreEqual("/img/first.jpg", agence.BiensDisponibles[0].ImagePrincipale);
        Assert.AreEqual(950m, agence.BiensDisponibles[0].Prix);
        Assert.AreEqual("Appartement", agence.BiensDisponibles[0].TypeBien);
        Assert.AreEqual(TypesTransactionBien.Location, agence.BiensDisponibles[0].TypeTransaction);
        Assert.AreEqual("Liège", agence.BiensDisponibles[0].Localite);
        Assert.AreEqual("4000", agence.BiensDisponibles[0].CodePostal);
    }

    [TestMethod]
    public async Task FindByIdShouldReturnAllActiveMembersExcludingRemovedPendingAndOtherAgency()
    {
        await using var context = CreateContext();
        context.Agences.AddRange(
            new AgenceEntity { Id = 1, Nom = "Immo Meuse" },
            new AgenceEntity { Id = 2, Nom = "Autre Agence" });

        context.Roles.AddRange(
            new IdentityRole { Id = "r-gest", Name = RoleNames.AgentGestionnaire },
            new IdentityRole { Id = "r-agent", Name = RoleNames.AgentImmobilier },
            new IdentityRole { Id = "r-client", Name = RoleNames.Client });

        context.Users.AddRange(
            new ApplicationUser { Id = "u-gest", Email = "gest@example.test", EmailConfirmed = true },
            new ApplicationUser { Id = "u-agent-a", Email = "a@example.test", EmailConfirmed = true },
            new ApplicationUser { Id = "u-agent-b", Email = "b@example.test", EmailConfirmed = true },
            new ApplicationUser { Id = "u-removed", Email = "removed@example.test", EmailConfirmed = true },
            new ApplicationUser { Id = "u-pending", Email = "pending@example.test", EmailConfirmed = false },
            new ApplicationUser { Id = "u-other", Email = "other@example.test", EmailConfirmed = true },
            new ApplicationUser { Id = "u-client", Email = "client@example.test", EmailConfirmed = true });

        context.UserRoles.AddRange(
            new IdentityUserRole<string> { UserId = "u-gest", RoleId = "r-gest" },
            new IdentityUserRole<string> { UserId = "u-agent-a", RoleId = "r-agent" },
            new IdentityUserRole<string> { UserId = "u-agent-b", RoleId = "r-agent" },
            new IdentityUserRole<string> { UserId = "u-removed", RoleId = "r-agent" },
            new IdentityUserRole<string> { UserId = "u-pending", RoleId = "r-agent" },
            new IdentityUserRole<string> { UserId = "u-other", RoleId = "r-agent" },
            new IdentityUserRole<string> { UserId = "u-client", RoleId = "r-client" });

        context.Utilisateurs.AddRange(
            new UtilisateurEntity { Id = 1, AgenceId = 1, IdentityUserId = "u-gest", Prenom = "Noah", Nom = "Lambert", Telephone = " +32 4 111 22 33 ", PhotoProfil = "/img/noah.jpg" },
            new UtilisateurEntity { Id = 2, AgenceId = 1, IdentityUserId = "u-agent-a", Prenom = "Claire", Nom = "Renard", Telephone = "+32 4 222 33 44", PhotoProfil = "  " },
            new UtilisateurEntity { Id = 3, AgenceId = 1, IdentityUserId = "u-agent-b", Prenom = "Alice", Nom = "Bernard", Telephone = "   " },
            new UtilisateurEntity { Id = 4, AgenceId = null, IdentityUserId = "u-removed", Prenom = "Hugo", Nom = "Parti", Telephone = "+32 4 333 44 55" },
            new UtilisateurEntity { Id = 5, AgenceId = 1, IdentityUserId = "u-pending", Prenom = "EnAttente", Nom = "Test" },
            new UtilisateurEntity { Id = 6, AgenceId = 2, IdentityUserId = "u-other", Prenom = "Paul", Nom = "Autre" },
            new UtilisateurEntity { Id = 7, AgenceId = 1, IdentityUserId = "u-client", Prenom = "Emma", Nom = "Client" });
        await context.SaveChangesAsync();

        var agence = await new AgenceRepository(context).FindByIdAsync(1);

        Assert.IsNotNull(agence);
        // Gestionnaire d'abord, puis agents triés par nom (Bernard avant Renard) ; agent retiré, non confirmé, autre agence et client exclus.
        CollectionAssert.AreEqual(new[] { 1, 3, 2 }, agence.EquipePublique.Select(m => m.Id).ToArray());
        Assert.AreEqual("+32 4 111 22 33", agence.EquipePublique[0].Telephone);
        Assert.AreEqual("/img/noah.jpg", agence.EquipePublique[0].Photo);
        Assert.IsNull(agence.EquipePublique[1].Telephone);
        Assert.IsNull(agence.EquipePublique[2].Photo);
    }

    [TestMethod]
    public async Task ReplaceLogoIsImmediatelyVisibleWhenReadingPublicAgency()
    {
        await using var context = CreateContext();
        context.Agences.Add(new AgenceEntity { Id = 42, Nom = "Immo Logo", Logo = "/uploads/agences/42/ancien.png" });
        await context.SaveChangesAsync();

        var gestionRepo = new GestionAgenceRepository(context);
        var publicRepo = new AgenceRepository(context);

        string? ancien = await gestionRepo.ReplaceLogoAsync(42, "/uploads/agences/42/nouveau.webp", CancellationToken.None);
        Assert.AreEqual("/uploads/agences/42/ancien.png", ancien);

        var agence = await publicRepo.FindByIdAsync(42, CancellationToken.None);
        Assert.IsNotNull(agence);
        Assert.AreEqual("/uploads/agences/42/nouveau.webp", agence.Logo);

        await gestionRepo.ReplaceLogoAsync(42, null, CancellationToken.None);
        var agenceSansLogo = await publicRepo.FindByIdAsync(42, CancellationToken.None);
        Assert.IsNotNull(agenceSansLogo);
        Assert.IsNull(agenceSansLogo.Logo);
    }

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }
}
