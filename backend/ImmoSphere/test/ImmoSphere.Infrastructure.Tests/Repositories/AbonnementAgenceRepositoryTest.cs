using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

/// <summary>Abonnement d'une agence (UC26, US 26.7) : souscription active d'un membre, annonces publiées et agents.</summary>
[TestClass]
public sealed class AbonnementAgenceRepositoryTest
{
    private const int AgenceId = 1;
    private const int AutreAgenceId = 2;
    private const int GestionnaireId = 10;
    private const int AgentId = 11;
    private const int ClientDeLAgenceId = 12;
    private const int AgentAutreAgenceId = 20;
    private const int StatutActifId = 1;
    private const int StatutExpireId = 2;
    private const int StatutAnnuleId = 3;
    private static readonly DateOnly Aujourdhui = new(2026, 12, 4);

    [TestMethod]
    public async Task ActiveSubscriptionOfAMemberEndingLastShouldBeTheAgencysOne()
    {
        await using var context = await CreateSeededContextAsync();

        var souscription = await new AbonnementAgenceRepository(context)
            .FindSouscriptionActiveAsync(AgenceId, Aujourdhui, CancellationToken.None);

        // L'expirée, la terminée hier et celle de l'autre agence sont ignorées.
        Assert.AreEqual(
            new SouscriptionAgence("Premium (démo)", 30, new DateOnly(2026, 11, 4), new DateOnly(2027, 11, 4), StatutSouscriptionAgence.Actif, 2),
            souscription);
    }

    [TestMethod]
    public async Task AgencyWithoutActiveSubscriptionShouldGetNull()
    {
        await using var context = await CreateSeededContextAsync();

        var souscription = await new AbonnementAgenceRepository(context)
            .FindSouscriptionActiveAsync(AgenceId, new DateOnly(2028, 1, 1), CancellationToken.None);

        Assert.IsNull(souscription);
    }

    [TestMethod]
    public async Task CapacitiesShouldCountPublishedListingsOfMembersAndAgentsOnly()
    {
        await using var context = await CreateSeededContextAsync();

        var capacites = await new AbonnementAgenceRepository(context).GetCapacitesAsync(AgenceId, CancellationToken.None);

        // Brouillon, annonce retirée et annonce de l'autre agence exclus ; le client rattaché n'est pas un agent.
        Assert.AreEqual(new CapacitesAgence(AnnoncesPubliees: 2, Agents: 2), capacites);
    }

    [TestMethod]
    public async Task CreationQuotaShouldInheritManagerPlanOnlyWhileActiveAndWithinAgency()
    {
        await using var context = await CreateSeededContextAsync();
        var biens = new BienRepository(context, NullLogger<BienRepository>.Instance);
        // La souscription personnelle de l'agent a expiré, celle du gestionnaire reste active.
        var date = new DateOnly(2027, 1, 1);
        var agent = await biens.GetCreationQuotaDataAsync($"user-{AgentId}", date, CancellationToken.None);
        var autreAgence = await biens.GetCreationQuotaDataAsync($"user-{AgentAutreAgenceId}", date, CancellationToken.None);
        var apresExpiration = await biens.GetCreationQuotaDataAsync(
            $"user-{AgentId}", new DateOnly(2027, 11, 5), CancellationToken.None);

        Assert.AreEqual("Premium (démo)", agent?.NomAbonnementActif);
        Assert.AreEqual("Découverte (démo)", autreAgence?.NomAbonnementActif);
        Assert.IsNotNull(apresExpiration);
        Assert.IsNull(apresExpiration.NomAbonnementActif);
    }

    // I2 : le quota de publication lit les mêmes chiffres que la page Abonnement, quel que soit l'agent qui publie.
    [TestMethod]
    public async Task PublicationQuotaShouldUseThePublishedListingsAndThePlanOfTheAgencyForAnyMember()
    {
        await using var context = await CreateSeededContextAsync();
        var biens = new BienRepository(context, NullLogger<BienRepository>.Instance);

        var quota = await biens.GetPublicationQuotaDataAsync($"user-{AgentId}", Aujourdhui, CancellationToken.None);
        var capacites = await new AbonnementAgenceRepository(context).GetCapacitesAsync(AgenceId, CancellationToken.None);
        var souscription = await new AbonnementAgenceRepository(context)
            .FindSouscriptionActiveAsync(AgenceId, Aujourdhui, CancellationToken.None);

        // L'agent a sa propre souscription « Découverte », mais la formule de l'agence est « Premium ».
        Assert.AreEqual(new DonneesQuotaPublicationAnnonce(true, capacites.AnnoncesPubliees, souscription!.NomFormule), quota);
        Assert.AreEqual(new DonneesQuotaPublicationAnnonce(true, 2, "Premium (démo)"), quota);
    }

    [TestMethod]
    public async Task ActiveListingsCountShouldExcludeRentedAndModeratedAndMatchQuotaWithoutSubscription()
    {
        await using var context = await CreateSeededContextAsync();
        context.EtatsVente.Add(new EtatVenteEntity { Id = 4, Libelle = EtatsCommerciauxBien.Loue });
        context.Biens.AddRange(
            Bien(107, AgentId, StatutAnnonce.Publiee, etatVenteId: 4),
            Bien(108, GestionnaireId, StatutAnnonce.RetireeParModeration, etatVenteId: 1));
        await context.SaveChangesAsync();

        var dateSansAbonnement = new DateOnly(2028, 1, 1);
        var capacites = await new AbonnementAgenceRepository(context).GetCapacitesAsync(AgenceId, CancellationToken.None);
        var quotaGestionnaire = await new BienRepository(context, NullLogger<BienRepository>.Instance)
            .GetPublicationQuotaDataAsync($"user-{GestionnaireId}", dateSansAbonnement, CancellationToken.None);
        var quotaAgent = await new BienRepository(context, NullLogger<BienRepository>.Instance)
            .GetPublicationQuotaDataAsync($"user-{AgentId}", dateSansAbonnement, CancellationToken.None);

        Assert.AreEqual(2, capacites.AnnoncesPubliees);
        Assert.AreEqual(new DonneesQuotaPublicationAnnonce(true, 2, null), quotaGestionnaire);
        Assert.AreEqual(new DonneesQuotaPublicationAnnonce(true, 2, null), quotaAgent);
    }

    [TestMethod]
    public async Task PublicationQuotaOfAnUnknownUserShouldBeNull()
    {
        await using var context = await CreateSeededContextAsync();

        var quota = await new BienRepository(context, NullLogger<BienRepository>.Instance)
            .GetPublicationQuotaDataAsync("user-inconnu", Aujourdhui, CancellationToken.None);

        Assert.IsNull(quota);
    }

    [TestMethod]
    public async Task CancelShouldMarkSelectedActiveSubscriptionCancelledWithoutTouchingOtherAgencyOrListings()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new AbonnementAgenceRepository(context);

        var resultat = await repo.ResilierSouscriptionActiveAsync(AgenceId, Aujourdhui, CancellationToken.None);

        Assert.AreEqual(ResultatResiliationSouscription.Resiliee, resultat);
        Assert.AreEqual(StatutAnnuleId, (await context.Souscriptions.FindAsync(1))!.StatutSouscriptionId);
        Assert.AreEqual(StatutActifId, (await context.Souscriptions.FindAsync(5))!.StatutSouscriptionId);
        // Aucune annonce publiée n'est supprimée ni dépubliée (4 publiées au total dont 2 actives, 1 vendue et 1 archivée).
        Assert.AreEqual(4, await context.Biens.CountAsync(b => b.StatutPublication == StatutAnnonce.Publiee && b.Annonceur.AgenceId == AgenceId));
        Assert.AreEqual(2, (await repo.GetCapacitesAsync(AgenceId, CancellationToken.None)).AnnoncesPubliees);
    }

    [TestMethod]
    public async Task CancelWhenOnlyCancelledSubscriptionRemainsShouldReportAlreadyCancelled()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new AbonnementAgenceRepository(context);

        Assert.AreEqual(ResultatResiliationSouscription.Resiliee, await repo.ResilierSouscriptionActiveAsync(AgenceId, Aujourdhui, CancellationToken.None));
        Assert.AreEqual(ResultatResiliationSouscription.Resiliee, await repo.ResilierSouscriptionActiveAsync(AgenceId, Aujourdhui, CancellationToken.None));
        Assert.AreEqual(ResultatResiliationSouscription.DejaResiliee, await repo.ResilierSouscriptionActiveAsync(AgenceId, Aujourdhui, CancellationToken.None));

        var resiliee = await repo.FindSouscriptionResilieeAsync(AgenceId, Aujourdhui, CancellationToken.None);
        Assert.IsNotNull(resiliee);
        Assert.AreEqual(StatutSouscriptionAgence.Resilie, resiliee.Statut);
        Assert.AreEqual("Premium (démo)", resiliee.NomFormule);
    }

    [TestMethod]
    public async Task GetFormulesShouldReturnAllDatabasePlans()
    {
        await using var context = await CreateSeededContextAsync();

        var formules = await new AbonnementAgenceRepository(context).GetFormulesAsync(CancellationToken.None);

        Assert.AreEqual(2, formules.Count);
        Assert.AreEqual(new FormuleAbonnement(1, "Découverte (démo)", 30), formules[0]);
        Assert.AreEqual(new FormuleAbonnement(2, "Premium (démo)", 30, 19.99m), formules[1]);
    }

    [TestMethod]
    public async Task FindFormuleShouldReturnPriceAndNullForUnknownPlan()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new AbonnementAgenceRepository(context);

        Assert.AreEqual(new FormuleAbonnement(2, "Premium (démo)", 30, 19.99m), await repo.FindFormuleAsync(2, CancellationToken.None));
        Assert.IsNull(await repo.FindFormuleAsync(99, CancellationToken.None));
    }

    [TestMethod]
    public async Task SubscribeWithoutActiveSubscriptionShouldCreateActiveSubscriptionOfTheManagerAndGiveThePlanQuota()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new AbonnementAgenceRepository(context);
        var debut = new DateOnly(2028, 1, 1);

        bool creee = await repo.CreerSouscriptionSiAucuneActiveAsync(
            new NouvelleSouscription(AgenceId, $"user-{GestionnaireId}", 2, debut, debut.AddDays(30)),
            CancellationToken.None);

        Assert.IsTrue(creee);
        var active = await repo.FindSouscriptionActiveAsync(AgenceId, debut, CancellationToken.None);
        Assert.AreEqual(new SouscriptionAgence("Premium (démo)", 30, debut, new DateOnly(2028, 1, 31), StatutSouscriptionAgence.Actif, 2), active);

        // Le quota de création d'annonces suit sans modification de BienRepository.
        var quota = await new BienRepository(context, NullLogger<BienRepository>.Instance)
            .GetCreationQuotaDataAsync($"user-{GestionnaireId}", debut, CancellationToken.None);
        Assert.AreEqual("Premium (démo)", quota?.NomAbonnementActif);
    }

    [TestMethod]
    public async Task SecondSubscriptionForTheSameAgencyShouldBeRefused()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new AbonnementAgenceRepository(context);
        var debut = new DateOnly(2028, 1, 1);
        var souscription = new NouvelleSouscription(AgenceId, $"user-{GestionnaireId}", 1, debut, debut.AddDays(30));

        Assert.IsTrue(await repo.CreerSouscriptionSiAucuneActiveAsync(souscription, CancellationToken.None));
        Assert.IsFalse(await repo.CreerSouscriptionSiAucuneActiveAsync(souscription, CancellationToken.None));
        // Une souscription active couvre déjà aujourd'hui dans les données de départ.
        Assert.IsFalse(await repo.CreerSouscriptionSiAucuneActiveAsync(
            souscription with { DateDebut = Aujourdhui },
            CancellationToken.None));
        Assert.AreEqual(1, await context.Souscriptions.CountAsync(s => s.DateDebut == debut));
    }

    [TestMethod]
    public async Task SubscriptionToRenewShouldBeTheActiveOneEndingLastWithItsPlan()
    {
        await using var context = await CreateSeededContextAsync();

        var souscription = await new AbonnementAgenceRepository(context)
            .FindSouscriptionARenouvelerAsync(AgenceId, Aujourdhui, CancellationToken.None);

        Assert.AreEqual(1, souscription?.Id);
        Assert.AreEqual(new FormuleAbonnement(2, "Premium (démo)", 30, 19.99m), souscription?.Formule);
        Assert.AreEqual(new DateOnly(2027, 11, 4), souscription?.DateFin);
    }

    [TestMethod]
    public async Task ExtendShouldMoveEndDateOnlyOnceWhenTheReadEndDateIsStillCurrent()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new AbonnementAgenceRepository(context);
        var finLue = new DateOnly(2027, 11, 4);

        Assert.IsTrue(await repo.ProlongerSouscriptionAsync(1, finLue, finLue.AddDays(30), CancellationToken.None));
        // Un second renouvellement fondé sur la même lecture (appel concurrent) ne prolonge pas deux fois.
        Assert.IsFalse(await repo.ProlongerSouscriptionAsync(1, finLue, finLue.AddDays(30), CancellationToken.None));

        Assert.AreEqual(new DateOnly(2027, 12, 4), (await context.Souscriptions.FindAsync(1))!.DateFin);
    }

    [TestMethod]
    public async Task ExtendOfCancelledSubscriptionShouldChangeNothing()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new AbonnementAgenceRepository(context);
        await repo.ResilierSouscriptionActiveAsync(AgenceId, Aujourdhui, CancellationToken.None);

        bool prolongee = await repo.ProlongerSouscriptionAsync(1, new DateOnly(2027, 11, 4), new DateOnly(2027, 12, 4), CancellationToken.None);

        Assert.IsFalse(prolongee);
        Assert.AreEqual(new DateOnly(2027, 11, 4), (await context.Souscriptions.FindAsync(1))!.DateFin);
    }

    private static async Task<ApplicationDbContext> CreateSeededContextAsync()
    {
        var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        context.Roles.AddRange(
            new IdentityRole(RoleNames.AgentGestionnaire) { Id = "role-gestionnaire" },
            new IdentityRole(RoleNames.AgentImmobilier) { Id = "role-agent" },
            new IdentityRole(RoleNames.Client) { Id = "role-client" });
        AddUser(context, GestionnaireId, AgenceId, "role-gestionnaire");
        AddUser(context, AgentId, AgenceId, "role-agent");
        AddUser(context, ClientDeLAgenceId, AgenceId, "role-client");
        AddUser(context, AgentAutreAgenceId, AutreAgenceId, "role-agent");

        context.StatutsSouscription.AddRange(
            new StatutSouscriptionEntity { Id = StatutActifId, Libelle = "Actif" },
            new StatutSouscriptionEntity { Id = StatutExpireId, Libelle = "Expiré" },
            new StatutSouscriptionEntity { Id = StatutAnnuleId, Libelle = "Annulé" });
        context.Abonnements.AddRange(
            new AbonnementEntity { Id = 1, Nom = "Découverte (démo)", Duree = 30 },
            new AbonnementEntity { Id = 2, Nom = "Premium (démo)", Duree = 30, Prix = 19.99m });
        context.Souscriptions.AddRange(
            Souscription(1, GestionnaireId, 2, StatutActifId, new DateOnly(2026, 11, 4), new DateOnly(2027, 11, 4)),
            Souscription(2, AgentId, 1, StatutActifId, new DateOnly(2026, 11, 1), new DateOnly(2026, 12, 31)),
            Souscription(3, AgentId, 1, StatutExpireId, new DateOnly(2026, 1, 1), new DateOnly(2030, 1, 1)),
            Souscription(4, GestionnaireId, 1, StatutActifId, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 3)),
            Souscription(5, AgentAutreAgenceId, 1, StatutActifId, null, new DateOnly(2031, 1, 1)));

        context.EtatsVente.AddRange(
            new EtatVenteEntity { Id = 1, Libelle = EtatsCommerciauxBien.Disponible },
            new EtatVenteEntity { Id = 2, Libelle = EtatsCommerciauxBien.Vendu },
            new EtatVenteEntity { Id = 3, Libelle = RegleAbonnementAgence.EtatVenteArchive });
        context.Biens.AddRange(
            Bien(100, GestionnaireId, StatutAnnonce.Publiee, etatVenteId: 1),
            Bien(101, AgentId, StatutAnnonce.Publiee, etatVenteId: 1),
            Bien(102, AgentId, StatutAnnonce.Brouillon, etatVenteId: 1),
            Bien(103, GestionnaireId, StatutAnnonce.Retiree, etatVenteId: 1),
            Bien(104, AgentAutreAgenceId, StatutAnnonce.Publiee, etatVenteId: 1),
            Bien(105, GestionnaireId, StatutAnnonce.Publiee, etatVenteId: 2),
            Bien(106, AgentId, StatutAnnonce.Publiee, etatVenteId: 3));

        await context.SaveChangesAsync();
        return context;
    }

    private static void AddUser(ApplicationDbContext context, int id, int agenceId, string roleId)
    {
        string identityUserId = $"user-{id}";
        context.Users.Add(new ApplicationUser { Id = identityUserId, Email = $"user{id}@example.test" });
        context.Utilisateurs.Add(new UtilisateurEntity
        {
            Id = id,
            Prenom = $"Prénom {id}",
            Nom = $"Nom {id}",
            IdentityUserId = identityUserId,
            AgenceId = agenceId,
        });
        context.UserRoles.Add(new IdentityUserRole<string> { UserId = identityUserId, RoleId = roleId });
    }

    private static SouscriptionEntity Souscription(int id, int utilisateurId, int abonnementId, int statutId, DateOnly? debut, DateOnly? fin) => new()
    {
        Id = id,
        UtilisateurId = utilisateurId,
        AbonnementId = abonnementId,
        StatutSouscriptionId = statutId,
        DateDebut = debut,
        DateFin = fin,
    };

    private static BienEntity Bien(int id, int annonceurId, StatutAnnonce statut, int? etatVenteId = null) => new()
    {
        Id = id,
        Titre = $"Bien {id}",
        AnnonceurId = annonceurId,
        StatutPublication = statut,
        EtatVenteId = etatVenteId,
    };
}
