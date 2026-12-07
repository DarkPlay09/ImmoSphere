using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

/// <summary>Tests de persistance EF Core pour les signalements d'avis (US 9.3 et US 23.2).</summary>
[TestClass]
public sealed class SignalementAvisRepositoryTest
{
    private const int AgenceId = 1;
    private const int AgentId = 10;
    private const int AuteurAvisId = 20;
    private const int Signaleur1Id = 30;
    private const int Signaleur2Id = 31;
    private const int AvisNoteId = 100;
    private const int AvisNonNoteId = 101;

    [TestMethod]
    public async Task CreerShouldPersistPendingReportAndKeepReviewVisible()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new SignalementAvisRepository(context);
        var avisRepo = new AvisRepository(context);
        var dateUtc = new DateTime(2026, 12, 5, 19, 30, 0, DateTimeKind.Utc);

        var signalement = await repo.CreerAsync(
            AvisNoteId,
            Signaleur1Id,
            ReferentielSignalementAvis.MotifSpam,
            "Publicité déguisée.",
            dateUtc);

        Assert.IsTrue(signalement.Id > 0);
        Assert.AreEqual(AvisNoteId, signalement.AvisId);
        Assert.AreEqual(ReferentielSignalementAvis.MotifSpam, signalement.Motif);
        Assert.AreEqual("Publicité déguisée.", signalement.Commentaire);
        Assert.AreEqual(dateUtc, signalement.DateSignalement);
        Assert.AreEqual(ReferentielSignalementAvis.StatutEnAttente, signalement.Statut);

        // L'avis signalé reste parfaitement visible dans les listes publiques.
        var page = await avisRepo.GetPageByAgenceAsync(AgenceId, 0, 10);
        Assert.AreEqual(1, page.Count);
        Assert.AreEqual(AvisNoteId, page[0].Id);
    }

    [TestMethod]
    public async Task ExisteAndGetAvisSignalesShouldBeScopedToTheCurrentUserOnly()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new SignalementAvisRepository(context);
        var dateUtc = new DateTime(2026, 12, 5, 19, 30, 0, DateTimeKind.Utc);

        await repo.CreerAsync(AvisNoteId, Signaleur1Id, ReferentielSignalementAvis.MotifHorsSujet, null, dateUtc);

        Assert.IsTrue(await repo.ExisteAsync(AvisNoteId, Signaleur1Id));
        Assert.IsFalse(await repo.ExisteAsync(AvisNoteId, Signaleur2Id));

        var pourSignaleur1 = await repo.GetAvisSignalesParUtilisateurAsync(Signaleur1Id, [AvisNoteId, 999]);
        var pourSignaleur2 = await repo.GetAvisSignalesParUtilisateurAsync(Signaleur2Id, [AvisNoteId, 999]);
        var pourAuteur = await repo.GetAvisSignalesParUtilisateurAsync(AuteurAvisId, [AvisNoteId]);

        CollectionAssert.AreEqual(new[] { AvisNoteId }, pourSignaleur1.ToArray());
        Assert.AreEqual(0, pourSignaleur2.Count);
        Assert.AreEqual(0, pourAuteur.Count);
    }

    [TestMethod]
    public async Task FindAvisPublicShouldIgnoreUnratedReviewsAndExposeAgencyAndAuthor()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new SignalementAvisRepository(context);

        var note = await repo.FindAvisPublicAsync(AvisNoteId);
        var nonNote = await repo.FindAvisPublicAsync(AvisNonNoteId);

        Assert.AreEqual(new CibleSignalementAvis(AvisNoteId, AuteurAvisId, AgenceId), note);
        Assert.IsNull(nonNote);
    }

    [TestMethod]
    public async Task UniqueConstraintRaceShouldTranslateToAvisDejaSignaleException()
    {
        await using var context = CreateContextThrowingPostgresError(PostgresErrorCodes.UniqueViolation);
        var repo = new SignalementAvisRepository(context);

        await Assert.ThrowsExactlyAsync<AvisDejaSignaleException>(
            () => repo.CreerAsync(AvisNoteId, Signaleur1Id, ReferentielSignalementAvis.MotifSpam, null, DateTime.UtcNow));
    }

    [TestMethod]
    public async Task ForeignKeyViolationShouldTranslateToAvisSignalementIntrouvableException()
    {
        await using var context = CreateContextThrowingPostgresError(PostgresErrorCodes.ForeignKeyViolation);
        var repo = new SignalementAvisRepository(context);

        await Assert.ThrowsExactlyAsync<AvisSignalementIntrouvableException>(
            () => repo.CreerAsync(AvisNoteId, Signaleur1Id, ReferentielSignalementAvis.MotifSpam, null, DateTime.UtcNow));
    }

    [TestMethod]
    public async Task ModelConfigurationShouldEnforceUniqueIndexAndCascadeDeleteOnAvis()
    {
        await using var context = await CreateSeededContextAsync();
        var entityType = context.Model.FindEntityType(typeof(SignalementAvisEntity));
        Assert.IsNotNull(entityType);

        var uniqueIndex = entityType.GetIndexes()
            .SingleOrDefault(i => i.IsUnique
                && i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(SignalementAvisEntity.AvisId), nameof(SignalementAvisEntity.AuteurId) }));
        Assert.IsNotNull(uniqueIndex);

        var avisFk = entityType.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(AvisEntity));
        Assert.AreEqual(DeleteBehavior.Cascade, avisFk.DeleteBehavior);
    }

    private static async Task<ApplicationDbContext> CreateSeededContextAsync()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"signalement-avis-{Guid.NewGuid()}")
            .Options;

        var context = new ApplicationDbContext(options);
        context.Agences.Add(new AgenceEntity { Id = AgenceId, Nom = "Immo Meuse" });
        context.Utilisateurs.AddRange(
            new UtilisateurEntity { Id = AgentId, IdentityUserId = "id-agent", Prenom = "Jean", Nom = "Agent", AgenceId = AgenceId },
            new UtilisateurEntity { Id = AuteurAvisId, IdentityUserId = "id-auteur", Prenom = "Marie", Nom = "Dupont" },
            new UtilisateurEntity { Id = Signaleur1Id, IdentityUserId = "id-s1", Prenom = "Luc", Nom = "Martin" },
            new UtilisateurEntity { Id = Signaleur2Id, IdentityUserId = "id-s2", Prenom = "Nadia", Nom = "Leroy" });
        context.Avis.AddRange(
            new AvisEntity
            {
                Id = AvisNoteId,
                AuteurId = AuteurAvisId,
                UtilisateurEvalueId = AgentId,
                NbEtoiles = 4,
                Libelle = "Bon suivi.",
                DatePublication = new DateTime(2026, 10, 1, 9, 0, 0, DateTimeKind.Utc),
            },
            new AvisEntity
            {
                Id = AvisNonNoteId,
                AuteurId = AuteurAvisId,
                UtilisateurEvalueId = AgentId,
                NbEtoiles = null,
                Libelle = "Sans note.",
                DatePublication = new DateTime(2026, 10, 2, 9, 0, 0, DateTimeKind.Utc),
            });
        await context.SaveChangesAsync();
        return context;
    }

    private static ApplicationDbContext CreateContextThrowingPostgresError(string sqlState)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"signalement-race-{Guid.NewGuid()}")
            .Options;
        return new PostgresErrorDbContext(options, sqlState);
    }

    private sealed class PostgresErrorDbContext(DbContextOptions<ApplicationDbContext> options, string sqlState)
        : ApplicationDbContext(options)
    {
        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            throw new DbUpdateException(
                "Erreur PostgreSQL simulée.",
                new PostgresException("Erreur simulée", "ERROR", "ERROR", sqlState));
    }
}
