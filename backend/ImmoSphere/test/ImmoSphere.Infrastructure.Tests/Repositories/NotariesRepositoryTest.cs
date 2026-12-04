using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class NotariesRepositoryTest
{
    [TestMethod]
    public async Task GetAllReturnsOnlyVerifiedUsersWithNotaryRole()
    {
        await using var context = CreateContext();
        AddReferenceData(context);
        AddProfile(context, 1, "Dubois", true, "notary-role", "claire@example.test");
        AddProfile(context, 2, "Lambert", false, "notary-role", "julien@example.test");
        AddProfile(context, 3, "Martin", true, "client-role", "alex@example.test");
        AddProfile(context, 4, "Robert", true, "notary-role", null);
        AddProfile(context, 5, "Adam", true, "notary-role", "alice@example.test");
        AddProfile(context, 6, "Bernard", true, "notary-role", "");
        AddProfile(context, 7, "Leroy", true, "notary-role", "   ");
        AddProfile(context, 8, "Simon", true, null, "simon@example.test");
        AddProfile(context, 9, "Petit", true, "notary-role", "petit@example.test", hasNotaryProfile: false);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var result = await new NotariesRepository(context).GetAllNotariesAsync();

        Assert.AreEqual(2, result.Count);
        Assert.AreEqual("user-5", result[0].Id);
        Assert.AreEqual("user-1", result[1].Id);
        Assert.AreEqual("Claire Dubois", result[1].FullName);
        Assert.AreEqual("Liège", result[1].Province);
        Assert.AreEqual("claire@example.test", result[1].Email);
        CollectionAssert.AreEqual(new[] { "FR", "NL" }, result[1].Languages.ToArray());
    }

    [TestMethod]
    [DataRow(false, "notary-role", "valid@example.test", true)]
    [DataRow(true, "client-role", "valid@example.test", true)]
    [DataRow(true, null, "valid@example.test", true)]
    [DataRow(true, "notary-role", null, true)]
    [DataRow(true, "notary-role", "", true)]
    [DataRow(true, "notary-role", " \t\r\n", true)]
    [DataRow(true, "notary-role", "valid@example.test", false)]
    public async Task GetAllExcludesIneligibleNotary(bool verified, string? roleId,
        string? email, bool hasNotaryProfile)
    {
        await using var context = CreateContext();
        AddReferenceData(context);
        AddProfile(context, 1, "Dubois", verified, roleId, email, hasNotaryProfile);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var result = await new NotariesRepository(context).GetAllNotariesAsync();

        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public async Task GetAllReturnsAnEmptyListWhenNoNotaryExists()
    {
        await using var context = CreateContext();

        var result = await new NotariesRepository(context).GetAllNotariesAsync();

        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public async Task GetAllSortsByLastNameThenFirstNameThenId()
    {
        await using var context = CreateContext();
        AddReferenceData(context);
        AddProfile(context, 4, "Dubois", true, "notary-role", "4@example.test", firstName: "Zoé");
        AddProfile(context, 3, "Dubois", true, "notary-role", "3@example.test", firstName: "Anne");
        AddProfile(context, 2, "Dubois", true, "notary-role", "2@example.test", firstName: "Anne");
        AddProfile(context, 1, "Adam", true, "notary-role", "1@example.test", firstName: "Zoé");
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var result = await new NotariesRepository(context).GetAllNotariesAsync();

        CollectionAssert.AreEqual(new[] { "user-1", "user-2", "user-3", "user-4" },
            result.Select(n => n.Id).ToArray());
    }

    [TestMethod]
    public async Task GetAllReturnsEmptyLanguagesWhenNoneAreRecorded()
    {
        await using var context = CreateContext();
        AddReferenceData(context);
        AddProfile(context, 1, "Dubois", true, "notary-role", "claire@example.test", hasLanguages: false);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var result = await new NotariesRepository(context).GetAllNotariesAsync();

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(0, result[0].Languages.Count);
    }

    [TestMethod]
    public async Task GetAllDoesNotDuplicateNotaryWithMultipleRoles()
    {
        await using var context = CreateContext();
        AddReferenceData(context);
        AddProfile(context, 1, "Dubois", true, "notary-role", "claire@example.test");
        context.UserRoles.Add(new IdentityUserRole<string> { UserId = "user-1", RoleId = "client-role" });
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var result = await new NotariesRepository(context).GetAllNotariesAsync();

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual("user-1", result[0].Id);
    }

    [TestMethod]
    public async Task GetAllPropagatesContextFailure()
    {
        var context = CreateContext();
        var repository = new NotariesRepository(context);
        await context.DisposeAsync();

        await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() => repository.GetAllNotariesAsync());
    }

    [TestMethod]
    public async Task GetAllPropagatesCancellation()
    {
        await using var context = CreateContext();
        AddReferenceData(context);
        AddProfile(context, 1, "Dubois", true, "notary-role", "claire@example.test");
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => new NotariesRepository(context).GetAllNotariesAsync(cts.Token));
    }

    private static ApplicationDbContext CreateContext() => new(
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static void AddReferenceData(ApplicationDbContext context)
    {
        context.Provinces.Add(new ProvinceEntity { Id = 1, Libelle = "Liège" });
        context.Roles.Add(new IdentityRole { Id = "notary-role", Name = RoleNames.Notaire });
        context.Roles.Add(new IdentityRole { Id = "client-role", Name = RoleNames.Client });
    }

    private static void AddProfile(ApplicationDbContext context, int id, string name,
        bool verified, string? roleId, string? email, bool hasNotaryProfile = true,
        string firstName = "Claire", bool hasLanguages = true)
    {
        var identityId = $"user-{id}";
        context.Users.Add(new ApplicationUser { Id = identityId, Email = email });
        if (roleId is not null)
            context.UserRoles.Add(new IdentityUserRole<string> { UserId = identityId, RoleId = roleId });
        context.Utilisateurs.Add(new UtilisateurEntity
        {
            Id = id, IdentityUserId = identityId, Nom = name, Prenom = firstName
        });
        if (!hasNotaryProfile)
            return;

        context.Notaries.Add(new NotaryEntity
        {
            UserId = id, ProvinceId = 1, IsVerified = verified,
            Languages = hasLanguages
                ? [new NotaryLanguageEntity { Code = "NL" }, new NotaryLanguageEntity { Code = "FR" }]
                : []
        });
    }
}
