using ImmoSphere.Domain.Core.Abonnement;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class AbonnementPersonnelRepositoryTest
{
    private const int ParticulierId = 10;
    private const int AgentId = 20;
    private const int AgenceId = 1;
    private static readonly DateOnly Aujourdhui = new(2026, 12, 4);

    [TestMethod]
    public async Task CountAnnoncesPublieesActivesShouldExcludeDraftsSoldRentedAndArchived()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new AbonnementPersonnelRepository(context);

        int count = await repo.CountAnnoncesPublieesActivesUtilisateurAsync(ParticulierId, CancellationToken.None);

        // Disponible + Sous option comptent (2) ; Brouillon, Vendu, Loué, Archivé et Retirée exclus.
        Assert.AreEqual(2, count);
    }

    [TestMethod]
    public async Task ParticularSubscriptionLifecycleShouldCreateExtendAndCancel()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new AbonnementPersonnelRepository(context);
        var finInitiale = new DateOnly(2027, 1, 4);

        bool creee = await repo.CreerSouscriptionSiAucuneActiveAsync(
            new NouvelleSouscriptionPersonnelle(ParticulierId, 1, Aujourdhui, finInitiale),
            CancellationToken.None);
        Assert.IsTrue(creee);
        Assert.IsFalse(await repo.CreerSouscriptionSiAucuneActiveAsync(
            new NouvelleSouscriptionPersonnelle(ParticulierId, 1, Aujourdhui, finInitiale),
            CancellationToken.None));

        var aRenouveler = await repo.FindSouscriptionARenouvelerAsync(ParticulierId, Aujourdhui, CancellationToken.None);
        Assert.IsNotNull(aRenouveler);
        Assert.IsTrue(await repo.ProlongerSouscriptionAsync(
            aRenouveler.Id, finInitiale, new DateOnly(2027, 2, 4), CancellationToken.None));

        var active = await repo.FindSouscriptionActiveUtilisateurAsync(ParticulierId, Aujourdhui, CancellationToken.None);
        Assert.AreEqual(new DateOnly(2027, 2, 4), active?.DateFin);

        var resiliation = await repo.ResilierSouscriptionActiveAsync(ParticulierId, Aujourdhui, CancellationToken.None);
        Assert.AreEqual(ResultatResiliationSouscription.Resiliee, resiliation);
        Assert.IsNull(await repo.FindSouscriptionActiveUtilisateurAsync(ParticulierId, Aujourdhui, CancellationToken.None));
        Assert.IsNotNull(await repo.FindSouscriptionResilieeUtilisateurAsync(ParticulierId, Aujourdhui, CancellationToken.None));
    }

    [TestMethod]
    public async Task FreeAccountWithoutSubscriptionShouldStillAddAndRead360Views()
    {
        await using var context = await CreateSeededContextAsync();
        var mediaRepo = new BienMediaRepository(context);
        var storage = new StubAssetStorage();
        var mediaService = new BienMediaService(mediaRepo, storage, new ConfigurationAnnonces());
        byte[] webp = [82, 73, 70, 70, 0, 0, 0, 0, 87, 69, 66, 80];

        // Le particulier n'a aucune souscription en base.
        Assert.IsFalse(await context.Souscriptions.AnyAsync(s => s.UtilisateurId == ParticulierId));

        var ajout = await mediaService.AddVue360Async(
            $"user-{ParticulierId}",
            102,
            webp,
            "image/webp",
            "Salon 360",
            "Vue panoramique du salon",
            CancellationToken.None);

        Assert.AreEqual(StatutDepotMediaBrouillon.Ajoute, ajout.Statut);
        var vues = await mediaService.GetVues360Async($"user-{ParticulierId}", 102, CancellationToken.None);
        Assert.IsNotNull(vues);
        Assert.AreEqual(1, vues.Count);
        Assert.AreEqual("Salon 360", vues[0].Libelle);
    }

    [TestMethod]
    public async Task FindCompteShouldDistinguishParticularFromAgencyManager()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new AbonnementPersonnelRepository(context);

        var particulier = await repo.FindCompteAsync($"user-{ParticulierId}", CancellationToken.None);
        var agent = await repo.FindCompteAsync($"user-{AgentId}", CancellationToken.None);

        Assert.AreEqual(new CompteAbonnement(ParticulierId, null, false), particulier);
        Assert.AreEqual(new CompteAbonnement(AgentId, AgenceId, true), agent);
    }

    private static async Task<ApplicationDbContext> CreateSeededContextAsync()
    {
        var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        context.Roles.Add(new IdentityRole(RoleNames.AgentGestionnaire) { Id = "role-gestionnaire" });
        context.Users.AddRange(
            new ApplicationUser { Id = $"user-{ParticulierId}", Email = "particulier@example.test" },
            new ApplicationUser { Id = $"user-{AgentId}", Email = "agent@example.test" });
        context.Utilisateurs.AddRange(
            new UtilisateurEntity { Id = ParticulierId, Prenom = "Léa", Nom = "Martin", IdentityUserId = $"user-{ParticulierId}" },
            new UtilisateurEntity { Id = AgentId, Prenom = "Noah", Nom = "Lambert", IdentityUserId = $"user-{AgentId}", AgenceId = AgenceId });
        context.UserRoles.Add(new IdentityUserRole<string> { UserId = $"user-{AgentId}", RoleId = "role-gestionnaire" });

        context.StatutsSouscription.AddRange(
            new StatutSouscriptionEntity { Id = 1, Libelle = RegleAbonnementAgence.StatutActif },
            new StatutSouscriptionEntity { Id = 2, Libelle = RegleAbonnementAgence.StatutAnnule });
        context.Abonnements.Add(new AbonnementEntity { Id = 1, Nom = "Premium", Prix = 10m, Duree = 30 });

        context.EtatsVente.AddRange(
            new EtatVenteEntity { Id = 1, Libelle = EtatsCommerciauxBien.Disponible },
            new EtatVenteEntity { Id = 2, Libelle = EtatsCommerciauxBien.SousOption },
            new EtatVenteEntity { Id = 3, Libelle = EtatsCommerciauxBien.Vendu },
            new EtatVenteEntity { Id = 4, Libelle = EtatsCommerciauxBien.Loue },
            new EtatVenteEntity { Id = 5, Libelle = RegleAbonnementAgence.EtatVenteArchive });

        context.Biens.AddRange(
            new BienEntity { Id = 100, Titre = "Actif 1", AnnonceurId = ParticulierId, StatutPublication = StatutAnnonce.Publiee, EtatVenteId = 1 },
            new BienEntity { Id = 101, Titre = "Actif 2", AnnonceurId = ParticulierId, StatutPublication = StatutAnnonce.Publiee, EtatVenteId = 2 },
            new BienEntity { Id = 102, Titre = "Brouillon", AnnonceurId = ParticulierId, StatutPublication = StatutAnnonce.Brouillon, EtatVenteId = 1 },
            new BienEntity { Id = 103, Titre = "Vendu", AnnonceurId = ParticulierId, StatutPublication = StatutAnnonce.Publiee, EtatVenteId = 3 },
            new BienEntity { Id = 104, Titre = "Loué", AnnonceurId = ParticulierId, StatutPublication = StatutAnnonce.Publiee, EtatVenteId = 4 },
            new BienEntity { Id = 105, Titre = "Archivé", AnnonceurId = ParticulierId, StatutPublication = StatutAnnonce.Publiee, EtatVenteId = 5 },
            new BienEntity { Id = 106, Titre = "Retirée", AnnonceurId = ParticulierId, StatutPublication = StatutAnnonce.Retiree, EtatVenteId = 1 });

        await context.SaveChangesAsync();
        return context;
    }

    private sealed class StubAssetStorage : IBienAssetStorage
    {
        public Task<string> SaveAsync(int bienId, string relativeRoot, ReadOnlyMemory<byte> content, string extension, CancellationToken cancellationToken) =>
            Task.FromResult($"/{relativeRoot}/{bienId}/vue{extension}");

        public Task DeleteAsync(string path, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
