using ImmoSphere.Domain.Exceptions.Profile;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using ImmoSphere.Infrastructure.Services.Email;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class UserRepositoryTest
{
    [TestMethod]
    public async Task ProfileEmailChangeRequiresATokenForTheNewAddress()
    {
        const string oldEmail = "ancienne@example.test";
        const string newEmail = "nouvelle@example.test";
        var databaseName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        services.AddDbContext<ApplicationDbContext>(options => options
            .UseInMemoryDatabase(databaseName)
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        services.AddIdentityCore<ApplicationUser>(options => options.User.RequireUniqueEmail = true)
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser { Id = "user", UserName = oldEmail, Email = oldEmail, EmailConfirmed = true };
        Assert.IsTrue((await users.CreateAsync(user)).Succeeded);
        db.Utilisateurs.Add(new UtilisateurEntity { IdentityUserId = user.Id, Nom = "Dupont", Prenom = "Alice" });
        await db.SaveChangesAsync();

        var service = new UpdateProfileService(new UserRepository(db, users, NullLogger<UserRepository>.Instance));
        var codes = new EmailChangeCodeService(users, scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>());
        var previousCode = await codes.GenerateAsync(user, newEmail);
        var code = await codes.GenerateAsync(user, newEmail);
        StringAssert.Matches(code, new System.Text.RegularExpressions.Regex("^[0-9]{6}$"));
        Assert.AreNotEqual(previousCode, code);
        Assert.IsNull(await codes.VerifyAsync(user, newEmail, previousCode));
        Assert.IsNull(await codes.VerifyAsync(user, "autre@example.test", code));
        var token = await codes.VerifyAsync(user, newEmail, code);
        Assert.IsNotNull(token);
        var missingToken = await Assert.ThrowsExactlyAsync<InvalidInformationsExeption>(() =>
            service.UpdateProfileWithProfessionalFieldsAsync(user.Id, "Alice", "Dupont", newEmail, null, null, null));
        Assert.AreEqual("EMAIL_CHANGE_CONFIRMATION_REQUIRED", missingToken.Code);
        var wrongAddress = await Assert.ThrowsExactlyAsync<InvalidInformationsExeption>(() =>
            service.UpdateProfileWithProfessionalFieldsAsync(user.Id, "Alice", "Dupont", "autre@example.test", null, null, null, token));
        Assert.AreEqual("EMAIL_CHANGE_INVALID_TOKEN", wrongAddress.Code);
        db.ChangeTracker.Clear();
        Assert.IsNotNull(await users.FindByEmailAsync(oldEmail));
        Assert.IsNull(await users.FindByEmailAsync(newEmail));

        var updated = await service.UpdateProfileWithProfessionalFieldsAsync(
            user.Id, "Alice", "Dupont", newEmail, null, null, null, token);
        Assert.AreEqual(newEmail, updated.Email);
        db.ChangeTracker.Clear();
        var confirmed = await users.FindByEmailAsync(newEmail);
        Assert.IsNotNull(confirmed);
        Assert.AreEqual(newEmail, confirmed.UserName);
        Assert.IsTrue(confirmed.EmailConfirmed);
        Assert.IsNull(await users.FindByEmailAsync(oldEmail));
        Assert.IsNull(await codes.VerifyAsync(confirmed, newEmail, code));
    }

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
        Assert.AreEqual("fr", withAgency.Language);
        Assert.IsTrue(await repository.UpdateLanguageAsync("agent-with-agency", "nl", default));
        Assert.AreEqual("nl", (await repository.GetUserNavigationContextAsync("agent-with-agency")).Language);
        Assert.AreEqual("fr", (await repository.GetUserNavigationContextAsync("agent-without-agency")).Language);
        Assert.IsFalse(await repository.UpdateLanguageAsync("unknown", "en", default));

        Assert.IsTrue(withAgency.HasAgency);
        Assert.IsNull(withoutAgency.PhotoUrl);
        Assert.IsFalse(withoutAgency.HasAgency);
        Assert.IsNull(missing.PhotoUrl);
        Assert.IsFalse(missing.HasAgency);
    }
}
