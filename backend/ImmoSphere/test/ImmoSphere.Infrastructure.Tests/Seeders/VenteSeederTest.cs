using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Persistence.Seeders;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Seeders;

[TestClass]
public sealed class VenteSeederTest
{
    private const int ClientId = 9;
    private const int VendeurId = 7;

    [TestMethod]
    public async Task SeedShouldGiveTheDemoClientThreeSalesWithOneReview()
    {
        await using var context = await CreateContextAsync();

        await VenteSeeder.SeedDemoVentesAsync(context);

        var ventes = await context.Ventes.ToListAsync();
        Assert.AreEqual(3, ventes.Count);
        Assert.IsTrue(ventes.All(v => v.AcheteurId == ClientId && v.VendeurId == VendeurId));
        var avis = await context.Avis.SingleAsync();
        Assert.AreEqual(ClientId, avis.AuteurId);
        Assert.AreEqual(VendeurId, avis.UtilisateurEvalueId);
        Assert.IsNotNull(avis.VenteId);
    }

    [TestMethod]
    public async Task SeedShouldBeIdempotentAndNotRecreateADeletedReview()
    {
        await using var context = await CreateContextAsync();
        await VenteSeeder.SeedDemoVentesAsync(context);
        context.Avis.Remove(await context.Avis.SingleAsync());
        await context.SaveChangesAsync();

        await VenteSeeder.SeedDemoVentesAsync(context);

        Assert.AreEqual(3, await context.Ventes.CountAsync());
        Assert.AreEqual(0, await context.Avis.CountAsync());
    }

    [TestMethod]
    public async Task SeedShouldDoNothingWhenADemoPropertyIsMissing()
    {
        await using var context = await CreateContextAsync(skipTitre: VenteSeeder.BienSansAvis2);

        await VenteSeeder.SeedDemoVentesAsync(context);

        Assert.AreEqual(0, await context.Ventes.CountAsync());
    }

    private static async Task<ApplicationDbContext> CreateContextAsync(string? skipTitre = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new ApplicationDbContext(options);

        var user = new ApplicationUser { Id = "user-client", UserName = AvisSeeder.EmailClient, Email = AvisSeeder.EmailClient };
        context.Users.Add(user);
        context.Utilisateurs.AddRange(
            new UtilisateurEntity { Id = ClientId, Nom = "Dubois", Prenom = "Emma", IdentityUserId = user.Id },
            new UtilisateurEntity { Id = VendeurId, Nom = "Martin", Prenom = "Léa", IdentityUserId = "user-vendeur" });

        string[] titres = [VenteSeeder.BienAvecAvis, VenteSeeder.BienSansAvis1, VenteSeeder.BienSansAvis2];
        context.Biens.AddRange(titres
            .Where(titre => titre != skipTitre)
            .Select(titre => new BienEntity { Titre = titre, AnnonceurId = VendeurId }));

        await context.SaveChangesAsync();
        return context;
    }
}
