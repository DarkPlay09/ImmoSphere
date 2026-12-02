using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

/// <summary>Avis reçus par le vendeur d'un bien (UC9, page d'un bien).</summary>
[TestClass]
public sealed class AvisRepositoryVendeurTest
{
    private const int AuteurId = 1;
    private const int VendeurId = 2;
    private const int AutreVendeurId = 3;

    private const int BienPublieId = 20;
    private const int BienBrouillonId = 21;
    private const int BienMasqueId = 22;
    private const int BienSansAnnonceurId = 23;
    private const int BienInconnuId = 99;

    [TestMethod]
    public async Task FindVendeurShouldReturnTheUserWhoPublishedThePublishedProperty()
    {
        await using var context = await CreateSeededContextAsync();
        var repository = new AvisRepository(context);

        Assert.AreEqual(new VendeurBien(VendeurId), await repository.FindVendeurDuBienPublieAsync(BienPublieId));
        Assert.AreEqual(new VendeurBien(null), await repository.FindVendeurDuBienPublieAsync(BienSansAnnonceurId));
    }

    [TestMethod]
    [DataRow(BienBrouillonId)]
    [DataRow(BienMasqueId)]
    [DataRow(BienInconnuId)]
    public async Task FindVendeurShouldReturnNullForAnUnpublishedOrUnknownProperty(int bienId)
    {
        await using var context = await CreateSeededContextAsync();

        Assert.IsNull(await new AvisRepository(context).FindVendeurDuBienPublieAsync(bienId));
    }

    [TestMethod]
    public async Task StatistiquesShouldOnlyCountRatedReviewsReceivedByTheSeller()
    {
        await using var context = await CreateSeededContextAsync();

        StatistiquesAvis statistiques = await new AvisRepository(context).GetStatistiquesByUtilisateurAsync(VendeurId);

        // Vendeur 2 : notes 5, 3 et 4 (l'avis sans note et celui de l'autre vendeur sont exclus).
        Assert.AreEqual(4.0, statistiques.Moyenne!.Value, 1e-9);
        CollectionAssert.AreEquivalent(
            new[] { new RepartitionNote(5, 1), new RepartitionNote(4, 1), new RepartitionNote(3, 1) },
            statistiques.Repartition.ToArray());
    }

    [TestMethod]
    public async Task PageShouldReturnTheSellerReviewsFromNewestToOldestWithSkipAndTake()
    {
        await using var context = await CreateSeededContextAsync();
        var repository = new AvisRepository(context);

        IReadOnlyList<AvisAgence> tous = await repository.GetPageByUtilisateurAsync(VendeurId, 0, 10);
        IReadOnlyList<AvisAgence> suivante = await repository.GetPageByUtilisateurAsync(VendeurId, 2, 2);

        // 12 et 11 ont la même date : le plus grand identifiant d'abord.
        CollectionAssert.AreEqual(new[] { 12, 11, 10 }, tous.Select(a => a.Id).ToArray());
        CollectionAssert.AreEqual(new[] { 10 }, suivante.Select(a => a.Id).ToArray());
        Assert.AreEqual("Marie D.", tous[0].NomAuteur);
    }

    private static async Task<ApplicationDbContext> CreateSeededContextAsync()
    {
        var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        context.Utilisateurs.AddRange(
            Utilisateur(AuteurId, "Marie", "Dupont"),
            Utilisateur(VendeurId, "Lucas", "Bernard"),
            Utilisateur(AutreVendeurId, "Léa", "Martin"));

        context.Biens.AddRange(
            Bien(BienPublieId, VendeurId),
            Bien(BienBrouillonId, VendeurId, brouillon: true),
            Bien(BienMasqueId, VendeurId, visible: false),
            Bien(BienSansAnnonceurId, publieParId: null));

        context.Avis.AddRange(
            Avis(10, VendeurId, 5, new DateTime(2026, 7, 5, 9, 0, 0, DateTimeKind.Utc)),
            Avis(11, VendeurId, 3, new DateTime(2026, 9, 15, 11, 30, 0, DateTimeKind.Utc)),
            Avis(12, VendeurId, 4, new DateTime(2026, 9, 15, 11, 30, 0, DateTimeKind.Utc)),
            // Exclus : avis sans note et avis d'un autre vendeur.
            Avis(13, VendeurId, null, new DateTime(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc)),
            Avis(14, AutreVendeurId, 1, new DateTime(2026, 10, 2, 8, 0, 0, DateTimeKind.Utc)));

        await context.SaveChangesAsync();
        return context;
    }

    private static UtilisateurEntity Utilisateur(int id, string prenom, string nom) => new()
    {
        Id = id,
        Prenom = prenom,
        Nom = nom,
        IdentityUserId = $"user-{id}",
    };

    private static BienEntity Bien(int id, int? publieParId, bool visible = true, bool brouillon = false) => new()
    {
        Id = id,
        Titre = $"Bien {id}",
        Localite = "Liège",
        PublieParId = publieParId,
        EstVisible = visible,
        EstBrouillon = brouillon,
    };

    private static AvisEntity Avis(int id, int evalueId, int? note, DateTime date) => new()
    {
        Id = id,
        AuteurId = AuteurId,
        UtilisateurEvalueId = evalueId,
        NbEtoiles = note,
        Libelle = $"Avis {id}",
        DatePublication = date,
    };
}
