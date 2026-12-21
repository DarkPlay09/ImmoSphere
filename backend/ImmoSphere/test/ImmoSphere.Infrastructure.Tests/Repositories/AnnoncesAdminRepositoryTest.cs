using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

/// <summary>Filtrage, pagination et suppression sans signalement pour l'administration (KAN-450).</summary>
[TestClass]
public sealed class AnnoncesAdminRepositoryTest
{
    private static readonly DateTimeOffset NowUtc = new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public async Task ListShouldPaginateSortByDateDescAndExcludeModeratedListings()
    {
        await using var db = await CreateSeededContextAsync();
        var repo = new AnnoncesAdminRepository(db);

        var page1 = await repo.ListAsync(new RechercheAnnoncesAdmin(
            null, FiltreEtatAnnonceAdmin.Tous, null, FiltreSignalementAnnonce.Tous, Page: 1, TaillePage: 2));
        var page2 = await repo.ListAsync(new RechercheAnnoncesAdmin(
            null, FiltreEtatAnnonceAdmin.Tous, null, FiltreSignalementAnnonce.Tous, Page: 2, TaillePage: 2));

        // 4 annonces visibles (la 5e est déjà RetireeParModeration).
        Assert.AreEqual(4, page1.Total);
        Assert.AreEqual(2, page1.TotalPages);
        Assert.AreEqual(2, page1.Elements.Count);
        Assert.AreEqual(2, page2.Elements.Count);
        Assert.AreEqual(103, page1.Elements[0].BienId);
        Assert.AreEqual(101, page1.Elements[1].BienId);
        Assert.AreEqual("/uploads/101-first.webp", page1.Elements[1].ImageUrl);
        Assert.AreEqual(2, page1.Agences.Count);
    }

    [TestMethod]
    public async Task ListShouldFilterByTextStateAgencyAndReportPresence()
    {
        await using var db = await CreateSeededContextAsync();
        var repo = new AnnoncesAdminRepository(db);

        var parRef = await repo.ListAsync(new RechercheAnnoncesAdmin(
            "AN-0101", FiltreEtatAnnonceAdmin.Tous, null, FiltreSignalementAnnonce.Tous, 1, 10));
        Assert.AreEqual(1, parRef.Total);
        Assert.AreEqual(101, parRef.Elements[0].BienId);

        var parAgence = await repo.ListAsync(new RechercheAnnoncesAdmin(
            null, FiltreEtatAnnonceAdmin.Tous, AgenceId: 1, FiltreSignalementAnnonce.Tous, 1, 10));
        Assert.AreEqual(2, parAgence.Total);

        var vendues = await repo.ListAsync(new RechercheAnnoncesAdmin(
            null, FiltreEtatAnnonceAdmin.Vendu, null, FiltreSignalementAnnonce.Tous, 1, 10));
        Assert.AreEqual(1, vendues.Total);
        Assert.AreEqual(103, vendues.Elements[0].BienId);
        Assert.AreEqual(ReglesAnnoncesAdmin.CodeEtatVendu, vendues.Elements[0].EtatCode);

        var signalees = await repo.ListAsync(new RechercheAnnoncesAdmin(
            null, FiltreEtatAnnonceAdmin.Tous, null, FiltreSignalementAnnonce.Signalees, 1, 10));
        Assert.AreEqual(1, signalees.Total);
        Assert.AreEqual(101, signalees.Elements[0].BienId);
        Assert.AreEqual(1, signalees.Elements[0].NombreSignalements);

        var nonSignalees = await repo.ListAsync(new RechercheAnnoncesAdmin(
            null, FiltreEtatAnnonceAdmin.Tous, null, FiltreSignalementAnnonce.NonSignalees, 1, 10));
        Assert.AreEqual(3, nonSignalees.Total);
        Assert.IsTrue(nonSignalees.Elements.All(e => e.NombreSignalements == 0));
    }

    [TestMethod]
    public async Task RemovingUnreportedListingShouldWithdrawItReturnAgencyIdAndHideItFromAllListings()
    {
        await using var db = await CreateSeededContextAsync();
        var moderationRepo = new ModerationAnnoncesRepository(db);
        var adminRepo = new AnnoncesAdminRepository(db);

        var first = await moderationRepo.RetirerAnnonceAsync(
            102, adminId: 1, ReglesAnnoncesAdmin.MotifSuppressionDirecte, NowUtc);

        Assert.AreEqual(ResultatRetraitAnnonce.Retiree, first.Resultat);
        Assert.AreEqual(1, first.AgenceId);
        Assert.AreEqual(StatutAnnonce.RetireeParModeration, (await db.Biens.FindAsync(102))!.StatutPublication);

        var second = await moderationRepo.RetirerAnnonceAsync(
            102, adminId: 1, ReglesAnnoncesAdmin.MotifSuppressionDirecte, NowUtc);
        Assert.AreEqual(ResultatRetraitAnnonce.DejaRetiree, second.Resultat);

        var remaining = await adminRepo.ListAsync(new RechercheAnnoncesAdmin(
            null, FiltreEtatAnnonceAdmin.Tous, null, FiltreSignalementAnnonce.Tous, 1, 10));
        Assert.IsFalse(remaining.Elements.Any(e => e.BienId == 102));
    }

    private static async Task<ApplicationDbContext> CreateSeededContextAsync()
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        db.Agences.AddRange(
            new AgenceEntity { Id = 1, Nom = "Agence Alpha" },
            new AgenceEntity { Id = 2, Nom = "Agence Beta" });

        db.Users.AddRange(
            new ApplicationUser { Id = "u-1", Email = "agent1@test" },
            new ApplicationUser { Id = "u-2", Email = "agent2@test" },
            new ApplicationUser { Id = "u-3", Email = "particulier@test" });

        db.Utilisateurs.AddRange(
            new UtilisateurEntity { Id = 10, IdentityUserId = "u-1", Prenom = "Alice", Nom = "Dupont", AgenceId = 1 },
            new UtilisateurEntity { Id = 11, IdentityUserId = "u-2", Prenom = "Bob", Nom = "Martin", AgenceId = 2 },
            new UtilisateurEntity { Id = 12, IdentityUserId = "u-3", Prenom = "Chloe", Nom = "Durand", AgenceId = null });

        db.EtatsVente.AddRange(
            new EtatVenteEntity { Id = 1, Libelle = EtatsCommerciauxBien.Disponible },
            new EtatVenteEntity { Id = 2, Libelle = EtatsCommerciauxBien.Vendu });

        db.Biens.AddRange(
            new BienEntity
            {
                Id = 101,
                Titre = "Maison signalée",
                Localite = "Liège",
                AnnonceurId = 10,
                StatutPublication = StatutAnnonce.Publiee,
                EtatVenteId = 1,
                DatePublication = new DateTime(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc),
                Images = [new ImageEntity { Id = 1, Chemin = "/uploads/101-first.webp", Ordre = 0 }],
            },
            new BienEntity
            {
                Id = 102,
                Titre = "Brouillon agence",
                Localite = "Namur",
                AnnonceurId = 10,
                StatutPublication = StatutAnnonce.Brouillon,
                DatePublication = null,
            },
            new BienEntity
            {
                Id = 103,
                Titre = "Loft vendu",
                Localite = "Bruxelles",
                AnnonceurId = 11,
                StatutPublication = StatutAnnonce.Publiee,
                EtatVenteId = 2,
                DatePublication = new DateTime(2026, 12, 15, 9, 0, 0, DateTimeKind.Utc),
            },
            new BienEntity
            {
                Id = 104,
                Titre = "Studio particulier",
                Localite = "Mons",
                AnnonceurId = 12,
                StatutPublication = StatutAnnonce.Publiee,
                EtatVenteId = 1,
                DatePublication = new DateTime(2026, 12, 5, 9, 0, 0, DateTimeKind.Utc),
            },
            new BienEntity
            {
                Id = 105,
                Titre = "Annonce déjà retirée",
                Localite = "Charleroi",
                AnnonceurId = 11,
                StatutPublication = StatutAnnonce.RetireeParModeration,
                DatePublication = new DateTime(2026, 12, 18, 9, 0, 0, DateTimeKind.Utc),
            });

        db.SignalementsBiens.Add(new SignalementBienEntity
        {
            Id = 1,
            BienId = 101,
            Motif = "SPAM",
            DateSignalement = new DateTime(2026, 12, 11, 10, 0, 0, DateTimeKind.Utc),
            Statut = ReglesModerationAdmin.StatutSignalementEnAttente,
        });

        await db.SaveChangesAsync();
        return db;
    }
}
