
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class HistoriqueConsultationBienRepositoryTest
{
    private static readonly DateTime ReferenceDate =
        new(2026, 12, 16, 10, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public async Task ShouldFindUtilisateurByIdentityId()
    {
        await using var context = CreateContext();

        context.Utilisateurs.Add(new UtilisateurEntity
        {
            Id = 1,
            Nom = "Test",
            Prenom = "Marc",
            IdentityUserId = "user-1"
        });

        await context.SaveChangesAsync();

        var repository =
            new HistoriqueConsultationBienRepository(context);

        var result = await repository.FindUtilisateurIdAsync(
            "user-1");

        Assert.AreEqual<int?>(1, result);
    }

    [TestMethod]
    public async Task ShouldReturnNullForUnknownIdentity()
    {
        await using var context = CreateContext();

        var repository =
            new HistoriqueConsultationBienRepository(context);

        Assert.IsNull(
            await repository.FindUtilisateurIdAsync("unknown"));
    }

    [TestMethod]
    public async Task ShouldReturnOnlyCurrentUserHistory()
    {
        await using var context = CreateContext();

        AddBien(context, 1);
        AddBien(context, 2);

        AddConsultation(context, 1, 1, ReferenceDate);
        AddConsultation(context, 2, 2, ReferenceDate);

        await context.SaveChangesAsync();

        var repository =
            new HistoriqueConsultationBienRepository(context);

        var result = await repository.GetRecentAsync(1, 10);

        CollectionAssert.AreEqual(
            new[] { 1 },
            result.Select(h => h.BienId).ToArray());
    }

    [TestMethod]
    public async Task ShouldOrderConsultationsByDescendingDate()
    {
        await using var context = CreateContext();

        AddBien(context, 1);
        AddBien(context, 2);
        AddBien(context, 3);

        AddConsultation(
            context, 1, 1, ReferenceDate.AddDays(-2));

        AddConsultation(
            context, 1, 2, ReferenceDate);

        AddConsultation(
            context, 1, 3, ReferenceDate.AddDays(-1));

        await context.SaveChangesAsync();

        var repository =
            new HistoriqueConsultationBienRepository(context);

        var result = await repository.GetRecentAsync(1, 10);

        CollectionAssert.AreEqual(
            new[] { 2, 3, 1 },
            result.Select(h => h.BienId).ToArray());
    }

    [TestMethod]
    public async Task ShouldUseDeterministicOrderForEqualDates()
    {
        await using var context = CreateContext();

        AddBien(context, 1);
        AddBien(context, 2);

        AddConsultation(context, 1, 2, ReferenceDate);
        AddConsultation(context, 1, 1, ReferenceDate);

        await context.SaveChangesAsync();

        var repository =
            new HistoriqueConsultationBienRepository(context);

        var result = await repository.GetRecentAsync(1, 10);

        CollectionAssert.AreEqual(
            new[] { 1, 2 },
            result.Select(h => h.BienId).ToArray());
    }

    [TestMethod]
    public async Task ShouldLimitReturnedConsultations()
    {
        await using var context = CreateContext();

        for (var id = 1; id <= 12; id++)
        {
            AddBien(context, id);

            AddConsultation(
                context,
                1,
                id,
                ReferenceDate.AddMinutes(id));
        }

        await context.SaveChangesAsync();

        var repository =
            new HistoriqueConsultationBienRepository(context);

        var result = await repository.GetRecentAsync(1, 10);

        Assert.AreEqual(10, result.Count);
        Assert.AreEqual(12, result[0].BienId);
        Assert.AreEqual(3, result[9].BienId);
    }

    [TestMethod]
    [DataRow(StatutAnnonce.Brouillon)]
    [DataRow(StatutAnnonce.Retiree)]
    [DataRow(StatutAnnonce.RetireeParModeration)]
    public async Task ShouldExcludeUnpublishedProperties(
        StatutAnnonce statut)
    {
        await using var context = CreateContext();

        AddBien(context, 1);
        AddBien(context, 2, statut);

        AddConsultation(context, 1, 1, ReferenceDate);
        AddConsultation(context, 1, 2, ReferenceDate);

        await context.SaveChangesAsync();

        var repository =
            new HistoriqueConsultationBienRepository(context);

        var result = await repository.GetRecentAsync(1, 10);

        CollectionAssert.AreEqual(
            new[] { 1 },
            result.Select(h => h.BienId).ToArray());
    }

    [TestMethod]
    public async Task ShouldReturnEmptyHistory()
    {
        await using var context = CreateContext();

        var repository =
            new HistoriqueConsultationBienRepository(context);

        var result = await repository.GetRecentAsync(1, 10);

        Assert.AreEqual(0, result.Count);
    }

    private static void AddBien(
        ApplicationDbContext context,
        int bienId,
        StatutAnnonce statut = StatutAnnonce.Publiee)
    {
        context.Biens.Add(new BienEntity
        {
            Id = bienId,
            Titre = $"Bien {bienId}",
            AnnonceurId = 1,
            TypeBienId = 1,
            TypeTransactionId = 1,
            StatutPublication = statut,
            DatePublication = statut == StatutAnnonce.Publiee
                ? ReferenceDate
                : null
        });
    }

    private static void AddConsultation(
        ApplicationDbContext context,
        int utilisateurId,
        int bienId,
        DateTime date)
    {
        context.HistoriquesConsultationsBiens.Add(
            new HistoriqueConsultationBienEntity
            {
                UtilisateurId = utilisateurId,
                BienId = bienId,
                ConsulteLeUtc = date
            });
    }

    private static ApplicationDbContext CreateContext()
    {
        var options =
            new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

        return new ApplicationDbContext(options);
    }
}
