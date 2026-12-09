using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Services;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class NotaryCaseRepositoryTest
{
    [TestMethod]
    public async Task OnlyAcceptedCasesOfConnectedVerifiedNotaryAreVisible()
    {
        await using var context = CreateContext();
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var repo = new NotaryCaseRepository(context, new TestEnvironment(root), new ConfigurationAnnonces());
        var service = new NotaryCaseService(repo);
        var accepted = await SeedAsync(context);
        var cases = await service.GetCasesAsync("user-1");
        Assert.AreEqual(1, cases.Count);
        Assert.AreEqual(accepted, cases[0].Id);
        Assert.AreEqual("user-3", cases[0].Client.Id);
        Assert.AreEqual("Maison", cases[0].Property.Type);
        Assert.AreEqual(250000m, cases[0].Property.Price);
        Assert.AreEqual("user-4", cases[0].Owner?.Id);
        Assert.AreEqual(0, cases[0].Documents.Count);
        Assert.AreEqual(1, await service.CountPendingRequestsAsync("user-1"));
        Assert.AreEqual(accepted, (await service.GetClientCasesAsync("user-1", "user-3")).Single().Id);
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => service.GetClientCasesAsync("user-1", "user-4"));
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => service.GetCaseAsync("user-2", accepted));
        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => service.GetCasesAsync("user-3"));
        context.Notaries.Single(n => n.UserId == 1).IsVerified = false;
        await context.SaveChangesAsync();
        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => service.GetCasesAsync("user-1"));
    }

    [TestMethod]
    public async Task DocumentDownloadRequiresAcceptedAssociationAndExistingFile()
    {
        await using var context = CreateContext();
        var accepted = await SeedAsync(context);
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        try
        {
            var folder = Path.Combine(root, "uploads", "peb", "1");
            Directory.CreateDirectory(folder);
            var filename = $"{Guid.NewGuid():N}.pdf";
            var bytes = "%PDF-1.4 test"u8.ToArray();
            await File.WriteAllBytesAsync(Path.Combine(folder, filename), bytes);
            context.Biens.Single(b => b.Id == 1).CheminPeb = $"/uploads/peb/1/{filename}";
            await context.SaveChangesAsync();
            var service = new NotaryCaseService(new NotaryCaseRepository(context, new TestEnvironment(root), new ConfigurationAnnonces()));
            Assert.AreEqual("peb", (await service.GetCaseAsync("user-1", accepted)).Documents.Single().Id);
            CollectionAssert.AreEqual(bytes, (await service.GetDocumentAsync("user-1", accepted, "peb")).Content);
            await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => service.GetDocumentAsync("user-2", accepted, "peb"));
            await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => service.GetDocumentAsync("user-1", accepted, "../other"));
            var pending = context.NotaryAssociations.Single(a => a.StatusId == NotaryAssociationStatuses.Pending).Id;
            await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => service.GetDocumentAsync("user-1", pending, "peb"));
            File.Delete(Path.Combine(folder, filename));
            Assert.AreEqual(0, (await service.GetCaseAsync("user-1", accepted)).Documents.Count);
            await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => service.GetDocumentAsync("user-1", accepted, "peb"));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    private static ApplicationDbContext CreateContext() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static async Task<Guid> SeedAsync(ApplicationDbContext context)
    {
        context.Roles.Add(new IdentityRole { Id = "notary-role", Name = RoleNames.Notaire });
        for (var id = 1; id <= 4; id++)
        {
            var identityId = $"user-{id}";
            context.Users.Add(new ApplicationUser { Id = identityId, Email = $"{identityId}@example.test" });
            context.Utilisateurs.Add(new UtilisateurEntity { Id = id, IdentityUserId = identityId, Nom = $"Nom{id}", Prenom = "Test" });
            if (id <= 2)
            {
                context.UserRoles.Add(new IdentityUserRole<string> { UserId = identityId, RoleId = "notary-role" });
                context.Notaries.Add(new NotaryEntity { UserId = id, IsVerified = true });
            }
        }
        context.TypesBien.Add(new TypeBienEntity { Id = 1, Libelle = "Maison" });
        context.TypesTransaction.Add(new TypeTransactionEntity { Id = 1, Libelle = "Vente" });
        foreach (var status in new[] { NotaryAssociationStatuses.Accepted, NotaryAssociationStatuses.Pending, NotaryAssociationStatuses.Refused })
            context.NotaryAssociationStatuses.Add(new NotaryAssociationStatusEntity { Id = status, Libelle = status.ToString() });
        var accepted = Guid.NewGuid();
        for (var id = 1; id <= 4; id++)
        {
            context.Biens.Add(new BienEntity { Id = id, Titre = "Maison", Prix = 250000m, TypeBienId = 1, TypeTransactionId = 1, AnnonceurId = 4 });
            context.NotaryAssociations.Add(new NotaryAssociationEntity { Id = id == 1 ? accepted : Guid.NewGuid(), BienId = id,
                UtilisateurId = 3, NotaryId = id == 4 ? 2 : 1, SubmittedAtUtc = DateTime.UtcNow,
                StatusId = id switch { 2 => NotaryAssociationStatuses.Pending, 3 => NotaryAssociationStatuses.Refused, _ => NotaryAssociationStatuses.Accepted } });
        }
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        return accepted;
    }

    private sealed class TestEnvironment(string root) : IWebHostEnvironment
    {
        public string WebRootPath { get; set; } = root;
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string ApplicationName { get; set; } = "ImmoSphere";
        public string EnvironmentName { get; set; } = "Test";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
