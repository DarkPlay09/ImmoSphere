using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Seeders;
using ImmoSphere.Infrastructure.Repositories;
using ImmoSphere.Infrastructure.Services.Email;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class NotaryRegistrationTest
{
    private static ServiceProvider CreateProvider()
    {
        var databaseName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options
            .UseInMemoryDatabase(databaseName)
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        services.AddIdentityCore<ApplicationUser>().AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
        return services.BuildServiceProvider();
    }

    [TestMethod]
    [DataRow("notaire", true)]
    [DataRow("utilisateur", false)]
    [DataRow("agent", false)]
    public async Task RegistrationCreatesNotaryProfileAndConfirmationPersistsVerification(string accountType, bool isNotary)
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        await IdentitySeeder.SeedRolesAsync(scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>());
        var repository = new UserRepository(db, userManager, NullLogger<UserRepository>.Instance);
        var email = "registration@example.test";
        var userId = await repository.CreateUserAsync("Demo", "Alice", email, "DemoPassword123!", accountType,
            isNotary ? "0999999922" : null);
        var profile = await db.Utilisateurs.SingleAsync(p => p.IdentityUserId == userId);
        var notary = await db.Notaries.SingleOrDefaultAsync(n => n.UserId == profile.Id);
        Assert.AreEqual(isNotary, notary != null);
        if (notary != null)
        {
            Assert.IsNull(notary.ProvinceId);
            Assert.IsFalse(notary.IsVerified);
        }
        Assert.IsFalse((await repository.GetAccountInfoAsync(userId))!.Value.IsVerified);

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["EmailConfirmation:HmacKey"] = Convert.ToBase64String(new byte[32])
        }).Build();
        var confirmation = new EmailConfirmationService(db, configuration, userManager);
        var code = await confirmation.GenerateCodeAsync(userId);
        Assert.IsTrue(await confirmation.VerifyCodeAsync(email, code));
        db.ChangeTracker.Clear();
        Assert.AreEqual(isNotary, (await repository.GetAccountInfoAsync(userId))!.Value.IsVerified);
        if (isNotary)
        {
            Assert.IsTrue((await db.Notaries.SingleAsync()).IsVerified);
            // Modifier les coordonnées ne doit pas annuler la validation.
            await repository.UpdateProfileAsync(userId, "Alice", "Demo", email, "+32470123456");
            Assert.IsTrue((await repository.GetAccountInfoAsync(userId))!.Value.IsVerified);
        }
    }

    [TestMethod]
    public async Task DemoSeederCreatesOnlyNotaryRowsAndPreservesExistingVerification()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        await IdentitySeeder.SeedRolesAsync(scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>());
        await IdentitySeeder.SeedDemoNotariesAsync(userManager, db, "DemoPassword123!");
        Assert.AreEqual(3, await db.Notaries.CountAsync());
        var liege = await db.Utilisateurs.SingleAsync(u => u.Nom == "Demo-Liege");
        var notary = await db.Notaries.SingleAsync(n => n.UserId == liege.Id);
        notary.IsVerified = true;
        await db.SaveChangesAsync();
        await IdentitySeeder.SeedDemoNotariesAsync(userManager, db, "DemoPassword123!");
        Assert.AreEqual(3, await db.Notaries.CountAsync());
        Assert.IsTrue((await db.Notaries.SingleAsync(n => n.UserId == liege.Id)).IsVerified);
        var admin = await db.Utilisateurs.SingleAsync(u => u.Nom == "Demo-Admin");
        Assert.IsFalse(await db.Notaries.AnyAsync(n => n.UserId == admin.Id));
    }
}
