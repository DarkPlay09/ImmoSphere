using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class AvisVenteRepositoryTest
{
    // Utilisateurs : 1 achète les biens 10 et 11 (vente 100 avec avis, vente 101 sans), 2 achète le bien 12 (vente 102).
    // 3 est le vendeur de toutes les ventes.
    private const string Acheteur = "identity-1";
    private const string AutreAcheteur = "identity-2";
    private const int AcheteurId = 1;
    private const int VendeurId = 3;
    private const int VenteAvecAvisId = 100;
    private const int VenteSansAvisId = 101;
    private const int VenteDUnAutreId = 102;
    private const int AvisExistantId = 50;

    // US 13.1 : seuls les biens achetés par l'utilisateur apparaissent.
    [TestMethod]
    public async Task GetAchatsShouldReturnOnlyTheUsersPurchasesMostRecentFirstWithTheirReview()
    {
        await using var context = await CreateSeededContextAsync();

        var achats = await new AvisVenteRepository(context).GetAchatsAsync(Acheteur);

        CollectionAssert.AreEqual(new[] { VenteSansAvisId, VenteAvecAvisId }, achats.Select(a => a.VenteId).ToArray());

        var avecAvis = achats[1];
        Assert.AreEqual("Maison à Liège", avecAvis.Bien.Titre);
        Assert.AreEqual("Liège", avecAvis.Bien.Ville);
        Assert.AreEqual("/images/premiere.jpg", avecAvis.Bien.ImageUrl);
        Assert.AreEqual("Léa M.", avecAvis.NomVendeur);
        Assert.AreEqual(DateTimeKind.Utc, avecAvis.DateVente.Kind);
        Assert.IsNotNull(avecAvis.Avis);
        Assert.AreEqual(AvisExistantId, avecAvis.Avis.Id);
        Assert.AreEqual(5, avecAvis.Avis.Note);
        Assert.AreEqual("Parfait", avecAvis.Avis.Commentaire);
        Assert.IsNull(achats[0].Avis);
        Assert.IsNull(achats[0].Bien.ImageUrl);
    }

    [TestMethod]
    public async Task GetAchatsOfAUserWithoutPurchaseShouldBeEmpty()
    {
        await using var context = await CreateSeededContextAsync();

        var achats = await new AvisVenteRepository(context).GetAchatsAsync("identity-inconnue");

        Assert.AreEqual(0, achats.Count);
    }

    [TestMethod]
    public async Task FindVenteAcheteeShouldReturnThePartiesAndTheExistingReview()
    {
        await using var context = await CreateSeededContextAsync();
        var repository = new AvisVenteRepository(context);

        Assert.AreEqual(
            new VenteAchetee(VenteAvecAvisId, AcheteurId, VendeurId, AvisExistantId),
            await repository.FindVenteAcheteeAsync(Acheteur, VenteAvecAvisId));
        Assert.IsNull((await repository.FindVenteAcheteeAsync(Acheteur, VenteSansAvisId))!.AvisId);
    }

    [TestMethod]
    public async Task FindVenteAcheteeOfAnotherBuyerShouldReturnNull()
    {
        await using var context = await CreateSeededContextAsync();

        Assert.IsNull(await new AvisVenteRepository(context).FindVenteAcheteeAsync(Acheteur, VenteDUnAutreId));
    }

    [TestMethod]
    public async Task AddShouldStoreTheReviewOnTheSaleFromTheBuyerAboutTheSeller()
    {
        await using var context = await CreateSeededContextAsync();
        var publication = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

        AvisVente avis = await new AvisVenteRepository(context).AddAsync(
            new NouvelAvisVente(VenteSansAvisId, AcheteurId, VendeurId, 4, "Bien", publication));

        var enBase = await context.Avis.AsNoTracking().SingleAsync(a => a.Id == avis.Id);
        Assert.AreEqual(VenteSansAvisId, enBase.VenteId);
        Assert.AreEqual(AcheteurId, enBase.AuteurId);
        Assert.AreEqual(VendeurId, enBase.UtilisateurEvalueId);
        Assert.AreEqual(4, enBase.NbEtoiles);
        Assert.AreEqual("Bien", enBase.Libelle);
        Assert.AreEqual(publication, enBase.DatePublication);
    }

    [TestMethod]
    public async Task DeleteShouldRemoveTheReview()
    {
        await using var context = await CreateSeededContextAsync();

        await new AvisVenteRepository(context).DeleteAsync(VenteAvecAvisId, AvisExistantId);

        Assert.IsFalse(await context.Avis.AnyAsync(a => a.Id == AvisExistantId));
    }

    [TestMethod]
    public async Task DeleteOfAReviewThatNoLongerExistsShouldBeNotFound()
    {
        await using var context = await CreateSeededContextAsync();

        await Assert.ThrowsExactlyAsync<AvisNotFoundException>(
            () => new AvisVenteRepository(context).DeleteAsync(VenteSansAvisId, AvisExistantId));
    }

    private static async Task<ApplicationDbContext> CreateSeededContextAsync()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new ApplicationDbContext(options);

        context.Utilisateurs.AddRange(
            new UtilisateurEntity { Id = AcheteurId, Prenom = "Emma", Nom = "Dubois", IdentityUserId = Acheteur },
            new UtilisateurEntity { Id = 2, Prenom = "John", Nom = "Doe", IdentityUserId = AutreAcheteur },
            new UtilisateurEntity { Id = VendeurId, Prenom = "Léa", Nom = "martin", IdentityUserId = "identity-3" });

        context.Biens.AddRange(
            new BienEntity
            {
                Id = 10,
                Titre = "Maison à Liège",
                Localite = "Liège",
                Images =
                [
                    new ImageEntity { Id = 1, Chemin = "/images/seconde.jpg", Ordre = 2 },
                    new ImageEntity { Id = 2, Chemin = "/images/premiere.jpg", Ordre = 1 },
                ],
            },
            new BienEntity { Id = 11, Titre = "Terrain", Localite = "Huy" },
            new BienEntity { Id = 12, Titre = "Studio", Localite = "Namur" });

        context.Ventes.AddRange(
            Vente(VenteAvecAvisId, 10, AcheteurId, new DateTime(2026, 6, 15, 10, 0, 0, DateTimeKind.Utc)),
            Vente(VenteSansAvisId, 11, AcheteurId, new DateTime(2026, 9, 1, 10, 0, 0, DateTimeKind.Utc)),
            Vente(VenteDUnAutreId, 12, 2, new DateTime(2026, 10, 1, 10, 0, 0, DateTimeKind.Utc)));

        context.Avis.Add(new AvisEntity
        {
            Id = AvisExistantId,
            VenteId = VenteAvecAvisId,
            AuteurId = AcheteurId,
            UtilisateurEvalueId = VendeurId,
            NbEtoiles = 5,
            Libelle = " Parfait ",
            DatePublication = new DateTime(2026, 7, 1, 9, 0, 0, DateTimeKind.Utc),
        });

        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        return context;
    }

    private static VenteEntity Vente(int id, int bienId, int acheteurId, DateTime date) => new()
    {
        Id = id,
        BienId = bienId,
        AcheteurId = acheteurId,
        VendeurId = VendeurId,
        DateVente = date,
    };
}
