using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Services;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class NotaryProfileRepositoryTest
{
    private static NotaryProfile ValidProfile() => new(1, "Rue de test", "12A", null,
        "4000", "Liège", "Description de test", ["fr", "nl"]);

    [TestMethod]
    public async Task ProfileCreationAndVerificationOnlyExposeApprovedNotaries()
    {
        await using var db = await CreateContext();
        var repository = new NotaryProfileRepository(db);
        var service = new NotaryProfileService(repository);
        Assert.IsNull(await service.GetAsync("notary"));
        var saved = await service.SaveAsync("notary", ValidProfile());
        Assert.IsFalse(saved.IsVerified);
        Assert.IsNull(saved.VerificationRequestId);
        CollectionAssert.AreEquivalent(new[] { "fr", "nl" }, saved.Profile.Languages.ToArray());
        Assert.AreEqual(0, (await new NotariesRepository(db).GetAllNotariesAsync()).Count);

        await service.RequestVerificationAsync("notary");
        var request = (await service.GetRequestsAsync()).Single();
        await service.RequestVerificationAsync("notary");
        Assert.AreEqual(request.RequestId, (await service.GetRequestsAsync()).Single().RequestId);
        Assert.AreEqual(0, (await new NotariesRepository(db).GetAllNotariesAsync()).Count);
        await service.DecideAsync(request.NotaryId, request.RequestId, true);
        Assert.IsTrue((await service.GetAsync("notary"))!.IsVerified);
        Assert.AreEqual(1, (await new NotariesRepository(db).GetAllNotariesAsync()).Count);

        await service.SaveAsync("notary", ValidProfile() with { Languages = ["en"] });
        var languageUpdate = (await service.GetAsync("notary"))!;
        Assert.IsTrue(languageUpdate.IsVerified);
        CollectionAssert.AreEqual(new[] { "en" }, languageUpdate.Profile.Languages.ToArray());
        await service.SaveAsync("notary", ValidProfile() with { Number = "99" });
        Assert.IsTrue((await service.GetAsync("notary"))!.IsVerified);
        Assert.AreEqual(1, (await new NotariesRepository(db).GetAllNotariesAsync()).Count);
    }

    [TestMethod]
    public async Task BceVerifiedNotaryKeepsVerificationAfterProfileChanges()
    {
        await using var db = await CreateContext();
        var user = await db.Utilisateurs.SingleAsync(u => u.IdentityUserId == "notary");
        user.NotaryBceNumber = "0999999922";
        db.Notaries.Add(new NotaryEntity { UserId = user.Id, IsVerified = true });
        await db.SaveChangesAsync();
        var service = new NotaryProfileService(new NotaryProfileRepository(db));

        // Le BCE suffit : aucune demande manuelle, même sans adresse enregistrée.
        await service.RequestVerificationAsync("notary");
        Assert.AreEqual(0, (await service.GetRequestsAsync()).Count);
        var saved = await service.SaveAsync("notary", ValidProfile());
        Assert.IsTrue(saved.IsVerified);
        Assert.IsNull(saved.VerificationRequestId);

        var updated = await service.SaveAsync("notary", ValidProfile() with { Number = "99", Languages = ["en"] });
        Assert.IsTrue(updated.IsVerified);
        Assert.IsTrue((await service.GetAsync("notary"))!.IsVerified);
        Assert.IsTrue((await new NotariesRepository(db).GetAllNotariesAsync()).Single().IsVerified);
        Assert.IsTrue((await db.Notaries.SingleAsync()).IsVerified);
    }

    [TestMethod]
    public async Task BceWithoutEmailConfirmationDoesNotVerifyProfile()
    {
        await using var db = await CreateContext();
        (await db.Utilisateurs.SingleAsync(u => u.IdentityUserId == "notary")).NotaryBceNumber = "0999999922";
        (await db.Users.SingleAsync(u => u.Id == "notary")).EmailConfirmed = false;
        await db.SaveChangesAsync();
        var service = new NotaryProfileService(new NotaryProfileRepository(db));

        Assert.IsFalse((await service.SaveAsync("notary", ValidProfile())).IsVerified);
        Assert.IsFalse((await service.GetAsync("notary"))!.IsVerified);
        Assert.AreEqual(0, (await new NotariesRepository(db).GetAllNotariesAsync()).Count);
    }

    [TestMethod]
    public async Task ModifiedAddressInvalidatesOldRequestAndRefusalAllowsResubmission()
    {
        await using var db = await CreateContext();
        var service = new NotaryProfileService(new NotaryProfileRepository(db));
        await service.SaveAsync("notary", ValidProfile());
        await service.RequestVerificationAsync("notary");
        var original = (await service.GetRequestsAsync()).Single();
        await service.SaveAsync("notary", ValidProfile() with { Street = "Autre rue" });
        Assert.AreEqual(0, (await service.GetRequestsAsync()).Count);
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => service.DecideAsync(original.NotaryId, original.RequestId, true));
        await service.RequestVerificationAsync("notary");
        var current = (await service.GetRequestsAsync()).Single();
        await service.DecideAsync(current.NotaryId, current.RequestId, false);
        Assert.IsFalse((await service.GetAsync("notary"))!.IsVerified);
        await service.RequestVerificationAsync("notary");
        Assert.AreNotEqual(current.RequestId, (await service.GetRequestsAsync()).Single().RequestId);
    }

    [TestMethod]
    public async Task ClientCannotReadOrWriteNotaryProfile()
    {
        await using var db = await CreateContext();
        var service = new NotaryProfileService(new NotaryProfileRepository(db));
        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => service.GetAsync("client"));
        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => service.SaveAsync("client", ValidProfile()));
        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => service.RequestVerificationAsync("client"));
    }

    [TestMethod]
    public async Task CannotRequestVerificationWithoutProfileOrConfirmedEmail()
    {
        await using var db = await CreateContext();
        var service = new NotaryProfileService(new NotaryProfileRepository(db));
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => service.RequestVerificationAsync("notary"));
        await service.SaveAsync("notary", ValidProfile());
        (await db.Users.SingleAsync(u => u.Id == "notary")).EmailConfirmed = false;
        await db.SaveChangesAsync();
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => service.RequestVerificationAsync("notary"));
    }

    [TestMethod]
    public async Task RejectsInvalidProfileAndUnknownProvince()
    {
        await using var db = await CreateContext();
        var service = new NotaryProfileService(new NotaryProfileRepository(db));
        var p = ValidProfile();
        foreach (var invalid in new[] { p with { Street = " " }, p with { Number = "" },
                     p with { City = "" }, p with { PostalCode = "40000" }, p with { PostalCode = "ABCD" },
                     p with { ProvinceId = 0 }, p with { ProvinceId = 999 }, p with { Languages = [] },
                     p with { Languages = ["es"] }, p with { Languages = ["fr", "fr"] },
                     p with { Description = new string('x', 2001) }, p with { Box = new string('x', 21) } })
            await Assert.ThrowsExactlyAsync<ArgumentException>(async () => await service.SaveAsync("notary", invalid));
        Assert.IsNull(await service.GetAsync("notary"));
    }

    private static async Task<ApplicationDbContext> CreateContext()
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Provinces.Add(new ProvinceEntity { Id = 1, Libelle = "Liège" });
        db.Roles.Add(new IdentityRole { Id = "notary-role", Name = RoleNames.Notaire });
        db.Roles.Add(new IdentityRole { Id = "client-role", Name = RoleNames.Client });
        db.Users.AddRange(new ApplicationUser { Id = "notary", Email = "notary@example.test", EmailConfirmed = true },
            new ApplicationUser { Id = "client", Email = "client@example.test", EmailConfirmed = true });
        db.UserRoles.AddRange(new IdentityUserRole<string> { UserId = "notary", RoleId = "notary-role" },
            new IdentityUserRole<string> { UserId = "client", RoleId = "client-role" });
        db.Utilisateurs.AddRange(new UtilisateurEntity { Id = 1, IdentityUserId = "notary", Nom = "Demo", Prenom = "Alice" },
            new UtilisateurEntity { Id = 2, IdentityUserId = "client", Nom = "Demo", Prenom = "Bob" });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return db;
    }
}
