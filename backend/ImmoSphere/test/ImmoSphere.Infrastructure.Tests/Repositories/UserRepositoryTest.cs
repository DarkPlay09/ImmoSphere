using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class UserRepositoryTest
{
    [TestMethod]
    [DataRow(RoleNames.Notaire, "0999999922", true, false, false)]
    [DataRow(RoleNames.Notaire, "0999999922", true, true, true)]
    [DataRow(RoleNames.Notaire, "0999999922", false, false, false)]
    [DataRow(RoleNames.Notaire, null, true, false, false)]
    [DataRow(RoleNames.Notaire, null, true, true, true)]
    [DataRow(RoleNames.Client, "0999999922", true, false, false)]
    [DataRow(RoleNames.AgentImmobilier, "0999999922", true, false, false)]
    [DataRow(RoleNames.AgentGestionnaire, "0999999922", true, false, false)]
    [DataRow(RoleNames.Administrateur, "0999999922", true, true, false)]
    [DataRow(RoleNames.ProprietaireParticulier, "0999999922", true, false, false)]
    public async Task GetAccountInfoReturnsVerificationOnlyForEligibleNotaries(
        string role, string? bceNumber, bool emailConfirmed, bool manuallyVerified, bool expected)
    {
        var databaseName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(databaseName));
        services.AddIdentityCore<ApplicationUser>().AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        db.Users.Add(new ApplicationUser { Id = "user", Email = "user@example.test", EmailConfirmed = emailConfirmed });
        db.Roles.Add(new IdentityRole { Id = "role", Name = role });
        db.UserRoles.Add(new IdentityUserRole<string> { UserId = "user", RoleId = "role" });
        db.Utilisateurs.Add(new UtilisateurEntity { Id = 1, IdentityUserId = "user", Nom = "Demo", Prenom = "Alice", NotaryBceNumber = bceNumber });
        if (manuallyVerified)
        {
            db.Notaries.Add(new NotaryEntity { UserId = 1, IsVerified = true });
        }
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var repository = new UserRepository(db, userManager, NullLogger<UserRepository>.Instance);
        var account = await repository.GetAccountInfoAsync("user");

        Assert.IsNotNull(account);
        Assert.AreEqual(expected, account.Value.IsVerified);
        Assert.AreEqual(role == RoleNames.ProprietaireParticulier ? RoleNames.Client : role, account.Value.Role);
        Assert.IsNull(await repository.GetAccountInfoAsync("unknown"));
        if (role == RoleNames.Notaire && manuallyVerified)
        {
            var notary = await db.Notaries.SingleAsync();
            notary.IsVerified = false;
            await db.SaveChangesAsync();
            Assert.IsFalse((await repository.GetAccountInfoAsync("user"))!.Value.IsVerified);
        }
    }

    [TestMethod]
    public async Task GetUserNavigationContextReturnsPhotoAndAgencyFlag()
    {
        var databaseName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(databaseName));
        services.AddIdentityCore<ApplicationUser>().AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        db.Agences.Add(new AgenceEntity { Id = 42, Nom = "Immo Test" });
        db.Utilisateurs.AddRange(
            new UtilisateurEntity
            {
                Id = 1,
                IdentityUserId = "agent-with-agency",
                Nom = "Lambert",
                Prenom = "Noah",
                PhotoProfil = "/uploads/avatars/noah.jpg",
                AgenceId = 42
            },
            new UtilisateurEntity
            {
                Id = 2,
                IdentityUserId = "agent-without-agency",
                Nom = "Laurent",
                Prenom = "Antoine",
                PhotoProfil = null,
                AgenceId = null
            });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var repository = new UserRepository(db, userManager, NullLogger<UserRepository>.Instance);

        var withAgency = await repository.GetUserNavigationContextAsync("agent-with-agency");
        var withoutAgency = await repository.GetUserNavigationContextAsync("agent-without-agency");
        var missing = await repository.GetUserNavigationContextAsync("unknown");

        Assert.AreEqual("/uploads/avatars/noah.jpg", withAgency.PhotoUrl);
        Assert.IsTrue(withAgency.HasAgency);
        Assert.IsNull(withoutAgency.PhotoUrl);
        Assert.IsFalse(withoutAgency.HasAgency);
        Assert.IsNull(missing.PhotoUrl);
        Assert.IsFalse(missing.HasAgency);
    }
}
