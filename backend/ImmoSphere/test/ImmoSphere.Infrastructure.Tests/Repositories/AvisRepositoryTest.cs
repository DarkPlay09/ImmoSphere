using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class AvisRepositoryTest
{
    private const int AgenceId = 33;
    private const int AutreAgenceId = 24;

    // Agents de l'agence 33 : 2 et 3 ; agent de l'agence 24 : 4 ; 5 n'appartient à aucune agence ; 1 est l'auteur.
    private const int AuteurId = 1;
    private const int AgentId = 2;
    private const int AutreAgentId = 3;
    private const int AgentAutreAgenceId = 4;
    private const int SansAgenceId = 5;

    [TestMethod]
    public async Task StatistiquesShouldOnlyCountRatedReviewsOfTheAgencyAgents()
    {
        await using var context = await CreateSeededContextAsync();

        StatistiquesAvis statistiques = await new AvisRepository(context).GetStatistiquesByAgenceAsync(AgenceId);

        // Agence 33 : notes 5, 4, 5 (l'avis sans note, ceux d'une autre agence et sans agence sont exclus).
        Assert.AreEqual(14 / 3.0, statistiques.Moyenne!.Value, 1e-9);
        CollectionAssert.AreEquivalent(
            new[] { new RepartitionNote(5, 2), new RepartitionNote(4, 1) },
            statistiques.Repartition.ToArray());
    }

    [TestMethod]
    public async Task StatistiquesWithoutReviewsShouldHaveNoAverageAndNoLevel()
    {
        await using var context = await CreateSeededContextAsync();
        context.Agences.Add(new AgenceEntity { Id = 99, Nom = "Sans avis" });
        await context.SaveChangesAsync();

        StatistiquesAvis statistiques = await new AvisRepository(context).GetStatistiquesByAgenceAsync(99);

        Assert.IsNull(statistiques.Moyenne);
        Assert.AreEqual(0, statistiques.Repartition.Count);
    }

    [TestMethod]
    public async Task PageShouldOnlyReturnRatedReviewsOfTheAgencyAgentsFromNewestToOldest()
    {
        await using var context = await CreateSeededContextAsync();

        IReadOnlyList<AvisAgence> avis = await new AvisRepository(context).GetPageByAgenceAsync(AgenceId, 0, 10);

        // 12 et 11 ont la même date : le plus grand identifiant d'abord.
        CollectionAssert.AreEqual(new[] { 12, 11, 10 }, avis.Select(a => a.Id).ToArray());
    }

    [TestMethod]
    public async Task PageShouldSkipAndTakeTheRequestedReviews()
    {
        await using var context = await CreateSeededContextAsync();
        var repository = new AvisRepository(context);

        IReadOnlyList<AvisAgence> premiere = await repository.GetPageByAgenceAsync(AgenceId, 0, 2);
        IReadOnlyList<AvisAgence> derniere = await repository.GetPageByAgenceAsync(AgenceId, 2, 2);

        CollectionAssert.AreEqual(new[] { 12, 11 }, premiere.Select(a => a.Id).ToArray());
        CollectionAssert.AreEqual(new[] { 10 }, derniere.Select(a => a.Id).ToArray());
    }

    [TestMethod]
    public async Task PageShouldMapAuthorNameRatingCommentAndUtcDate()
    {
        await using var context = await CreateSeededContextAsync();

        AvisAgence avis = (await new AvisRepository(context).GetPageByAgenceAsync(AgenceId, 2, 1)).Single();

        Assert.AreEqual(10, avis.Id);
        Assert.AreEqual("Marie D.", avis.NomAuteur);
        Assert.AreEqual(5, avis.Note);
        Assert.AreEqual("Très bon suivi.", avis.Commentaire);
        Assert.AreEqual(new DateTime(2026, 7, 5, 9, 0, 0, DateTimeKind.Utc), avis.DatePublication);
        Assert.AreEqual(DateTimeKind.Utc, avis.DatePublication.Kind);
    }

    private static async Task<ApplicationDbContext> CreateSeededContextAsync()
    {
        var context = CreateContext();

        context.Agences.AddRange(
            new AgenceEntity { Id = AgenceId, Nom = "Uccle Patrimoine" },
            new AgenceEntity { Id = AutreAgenceId, Nom = "Horizon Immo Liège" });

        context.Utilisateurs.AddRange(
            Utilisateur(AuteurId, "Marie", "Dupont", agenceId: null),
            Utilisateur(AgentId, "Agent", "Un", AgenceId),
            Utilisateur(AutreAgentId, "Agent", "Deux", AgenceId),
            Utilisateur(AgentAutreAgenceId, "Agent", "Trois", AutreAgenceId),
            Utilisateur(SansAgenceId, "Agent", "Quatre", agenceId: null));

        context.Avis.AddRange(
            Avis(10, AgentId, 5, new DateTime(2026, 7, 5, 9, 0, 0, DateTimeKind.Utc), "  Très bon suivi.  "),
            Avis(11, AutreAgentId, 4, new DateTime(2026, 9, 15, 11, 30, 0, DateTimeKind.Utc)),
            Avis(12, AgentId, 5, new DateTime(2026, 9, 15, 11, 30, 0, DateTimeKind.Utc)),
            // Exclus : avis sans note, avis d'un agent d'une autre agence, avis d'un utilisateur sans agence.
            Avis(13, AgentId, null, new DateTime(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc)),
            Avis(14, AgentAutreAgenceId, 1, new DateTime(2026, 10, 2, 8, 0, 0, DateTimeKind.Utc)),
            Avis(15, SansAgenceId, 1, new DateTime(2026, 10, 3, 8, 0, 0, DateTimeKind.Utc)));

        await context.SaveChangesAsync();
        return context;
    }

    private static UtilisateurEntity Utilisateur(int id, string prenom, string nom, int? agenceId) => new()
    {
        Id = id,
        Prenom = prenom,
        Nom = nom,
        IdentityUserId = $"user-{id}",
        AgenceId = agenceId,
    };

    private static AvisEntity Avis(int id, int evalueId, int? note, DateTime date, string libelle = "Avis") => new()
    {
        Id = id,
        AuteurId = AuteurId,
        UtilisateurEvalueId = evalueId,
        NbEtoiles = note,
        Libelle = libelle,
        DatePublication = date,
    };

    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }
}
