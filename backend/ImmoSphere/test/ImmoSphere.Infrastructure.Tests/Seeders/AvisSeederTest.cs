using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Persistence.Seeders;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Seeders;

[TestClass]
public sealed class AvisSeederTest
{
    private const int ImmoMeuseId = 1;
    private const int HabitatMosanId = 2;
    private const int AgentId = 8;
    private const int ExpectedAvisCount = 12;

    [TestMethod]
    public async Task SeedShouldGiveTwelveVariedReviewsToTheDemoAgentOnly()
    {
        await using var context = await CreateContextWithDemoAccountsAsync();

        await AvisSeeder.SeedDemoAvisAsync(context);

        var avis = await context.Avis.ToListAsync();
        Assert.AreEqual(ExpectedAvisCount, avis.Count);
        Assert.IsTrue(avis.All(a => a.UtilisateurEvalueId == AgentId));
        CollectionAssert.AreEquivalent(new int?[] { 1, 2, 3, 4, 5 }, avis.Select(a => a.NbEtoiles).Distinct().ToArray());
        Assert.AreEqual(ExpectedAvisCount, avis.Select(a => a.DatePublication).Distinct().Count());
    }

    [TestMethod]
    public async Task SeedShouldBeIdempotent()
    {
        await using var context = await CreateContextWithDemoAccountsAsync();

        await AvisSeeder.SeedDemoAvisAsync(context);
        await AvisSeeder.SeedDemoAvisAsync(context);

        Assert.AreEqual(ExpectedAvisCount, await context.Avis.CountAsync());
    }

    [TestMethod]
    public async Task SeedShouldOnlyAddMissingReviews()
    {
        await using var context = await CreateContextWithDemoAccountsAsync();
        await AvisSeeder.SeedDemoAvisAsync(context);
        var premier = await context.Avis.OrderBy(a => a.Id).FirstAsync();
        context.Avis.Remove(premier);
        await context.SaveChangesAsync();

        await AvisSeeder.SeedDemoAvisAsync(context);

        Assert.AreEqual(ExpectedAvisCount, await context.Avis.CountAsync());
    }

    [TestMethod]
    public async Task SeedShouldDoNothingWhenADemoAccountIsMissing()
    {
        await using var context = await CreateContextWithDemoAccountsAsync(skipEmail: AvisSeeder.EmailJohn);

        await AvisSeeder.SeedDemoAvisAsync(context);

        Assert.AreEqual(0, await context.Avis.CountAsync());
    }

    private static async Task<ApplicationDbContext> CreateContextWithDemoAccountsAsync(string? skipEmail = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new ApplicationDbContext(options);

        context.Agences.AddRange(
            new AgenceEntity { Id = ImmoMeuseId, Nom = "Immo Meuse (démo)" },
            new AgenceEntity { Id = HabitatMosanId, Nom = "Habitat Mosan (démo)" });

        (int Id, string Email, int? AgenceId)[] comptes =
        [
            (7, AvisSeeder.EmailProprietaire, null),
            (AgentId, AvisSeeder.EmailAgent, ImmoMeuseId),
            (9, AvisSeeder.EmailClient, null),
            (10, AvisSeeder.EmailJohn, null),
        ];
        foreach (var (id, email, agenceId) in comptes.Where(c => c.Email != skipEmail))
        {
            var user = new ApplicationUser { Id = $"user-{id}", UserName = email, Email = email };
            context.Users.Add(user);
            context.Utilisateurs.Add(new UtilisateurEntity
            {
                Id = id,
                Nom = "Demo",
                Prenom = "Compte",
                IdentityUserId = user.Id,
                AgenceId = agenceId,
            });
        }

        await context.SaveChangesAsync();
        return context;
    }
}
