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

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }
}
