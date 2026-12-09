using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

/// <summary>Annonces d'une agence (UC26, US 26.3) : biens des agents de l'agence, filtres, compteurs et pagination.</summary>
[TestClass]
public sealed class AnnoncesAgenceRepositoryTest
{
    private const int AgenceId = 1;
    private const int AutreAgenceId = 2;
    private const int GestionnaireId = 10;
    private const int AgentId = 11;
    private const int ClientDeLAgenceId = 13;
    private const int AgentAutreAgenceId = 20;
    private const int Vente = 1;
    private const int Location = 2;
    private const int Maison = 1;
    private const int Appartement = 2;
    private const int SousOption = 1;
    private const int Vendu = 2;
    private const int Archive = 3;

    private static readonly DateTime DebutTrimestre = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly ContexteAnnoncesAgence Contexte = new(AgenceId, $"user-{GestionnaireId}", DebutTrimestre);
    private static readonly RechercheAnnoncesAgence SansFiltre = new(null, null, null, null, null, TriAnnoncesAgence.PlusRecentes, 1, 50);

    [TestMethod]
    public async Task ListShouldOnlyReturnTheListingsOfTheAgentsOfTheAgency()
    {
        await using var context = await CreateSeededContextAsync();

        var page = await new AnnoncesAgenceRepository(context).ListAnnoncesAsync(Contexte, SansFiltre, CancellationToken.None);

        // Ni le bien du client rattaché à l'agence ni celui de l'agent d'une autre agence.
        CollectionAssert.AreEqual(new[] { 106, 105, 104, 103, 102, 101, 100 }, page.Annonces.Select(a => a.Id).ToArray());
        Assert.AreEqual(7, page.Total);
    }

    [TestMethod]
    public async Task ListingShouldCarryTheResponsibleAgentAndHideAConfidentialStreet()
    {
        await using var context = await CreateSeededContextAsync();

        var page = await new AnnoncesAgenceRepository(context).ListAnnoncesAsync(Contexte, SansFiltre, CancellationToken.None);

        var annonce = page.Annonces.Single(a => a.Id == 103);
        Assert.AreEqual(new AgentResponsableAnnonce(AgentId, "Claire", "Renard", null), annonce.Agent);
        Assert.IsFalse(annonce.EstAnnonceDuGestionnaire);
        Assert.IsNull(annonce.Adresse.Rue);
        Assert.AreEqual("photo-1.jpg", annonce.ImagePrincipale);
        Assert.AreEqual(EtatsCommerciauxBien.SousOption, annonce.EtatCommercial);
        Assert.IsTrue(page.Annonces.Single(a => a.Id == 100).EstAnnonceDuGestionnaire);
        Assert.AreEqual("Quai de la Meuse", page.Annonces.Single(a => a.Id == 100).Adresse.Rue);
        Assert.IsNull(page.Annonces.Single(a => a.Id == 101).EtatCommercial, "Un brouillon n'a pas d'état commercial.");
    }

    [TestMethod]
    [DataRow("MEUSE", new[] { 100 })]
    [DataRow("namur", new[] { 104, 103 })]
    [DataRow("5000", new[] { 104, 103 })]
    [DataRow("secrète", new int[0])]
    [DataRow("autre agence", new int[0])]
    public async Task SearchShouldMatchTitleCityPostalCodeOrStreetIgnoringCase(string texte, int[] attendus)
    {
        await using var context = await CreateSeededContextAsync();

        var page = await new AnnoncesAgenceRepository(context).ListAnnoncesAsync(
            Contexte, SansFiltre with { Texte = texte.ToLowerInvariant() }, CancellationToken.None);

        CollectionAssert.AreEqual(attendus, page.Annonces.Select(a => a.Id).ToArray());
    }

    [TestMethod]
    [DataRow(StatutFiltreAnnonce.Publiee, new[] { 105, 104, 103, 100 })]
    [DataRow(StatutFiltreAnnonce.Brouillon, new[] { 101 })]
    [DataRow(StatutFiltreAnnonce.Retiree, new[] { 106, 102 })]
    [DataRow(StatutFiltreAnnonce.Archivee, new[] { 105 })]
    public async Task StatusFilterShouldFollowTheTabs(StatutFiltreAnnonce statut, int[] attendus)
    {
        await using var context = await CreateSeededContextAsync();

        var page = await new AnnoncesAgenceRepository(context).ListAnnoncesAsync(
            Contexte, SansFiltre with { Statut = statut }, CancellationToken.None);

        CollectionAssert.AreEqual(attendus, page.Annonces.Select(a => a.Id).ToArray());
    }

    [TestMethod]
    public async Task AgentTransactionAndTypeFiltersShouldCombine()
    {
        await using var context = await CreateSeededContextAsync();
        var recherche = SansFiltre with { AgentId = AgentId, TypeTransactionId = Vente, TypeBienId = Appartement };

        var page = await new AnnoncesAgenceRepository(context).ListAnnoncesAsync(Contexte, recherche, CancellationToken.None);

        CollectionAssert.AreEqual(new[] { 103 }, page.Annonces.Select(a => a.Id).ToArray());
    }

    [TestMethod]
    public async Task CountsShouldIgnoreTheStatusButFollowTheOtherFilters()
    {
        await using var context = await CreateSeededContextAsync();

        var page = await new AnnoncesAgenceRepository(context).ListAnnoncesAsync(
            Contexte, SansFiltre with { AgentId = GestionnaireId, Statut = StatutFiltreAnnonce.Brouillon }, CancellationToken.None);

        Assert.AreEqual(new CompteursAnnoncesAgence(5, 2, 1, 2, 1), page.Compteurs);
        Assert.AreEqual(1, page.Total);
    }

    [TestMethod]
    public async Task IndicatorsShouldCoverTheWholeAgency()
    {
        await using var context = await CreateSeededContextAsync();

        var page = await new AnnoncesAgenceRepository(context).ListAnnoncesAsync(
            Contexte, SansFiltre with { Texte = "aucun résultat" }, CancellationToken.None);

        // Vendu ce trimestre : seule la vente enregistrée après le début du trimestre compte.
        Assert.AreEqual(new IndicateursAnnoncesAgence(4, 1, 1, 1), page.Indicateurs);
        Assert.AreEqual(CompteursAnnoncesAgence.Aucun, page.Compteurs);
    }

    [TestMethod]
    public async Task PaginationAndPriceSortShouldBeAppliedByTheDatabase()
    {
        await using var context = await CreateSeededContextAsync();
        var recherche = SansFiltre with { Tri = TriAnnoncesAgence.PrixCroissant, Page = 2, TaillePage = 3 };

        var page = await new AnnoncesAgenceRepository(context).ListAnnoncesAsync(Contexte, recherche, CancellationToken.None);

        // Ventes par prix croissant (100, 103, 104, 102), puis locations (105, 106) ; le brouillon sans prix (101) en dernier.
        CollectionAssert.AreEqual(new[] { 102, 105, 106 }, page.Annonces.Select(a => a.Id).ToArray());
        Assert.AreEqual((7, 2, 3), (page.Total, page.Page, page.TaillePage));
    }

    // I5 : un loyer de 1 150 €/mois ne se classe pas entre des prix de vente.
    [TestMethod]
    [DataRow(TriAnnoncesAgence.PrixCroissant, new[] { 100, 103, 104, 102, 109, 105, 106, 101 })]
    [DataRow(TriAnnoncesAgence.PrixDecroissant, new[] { 102, 104, 103, 100, 106, 105, 109, 101 })]
    public async Task PriceSortShouldListSalesThenRentalsEachByPrice(TriAnnoncesAgence tri, int[] attendus)
    {
        await using var context = await CreateSeededContextAsync();
        context.Biens.Add(Bien(109, AgentId, StatutAnnonce.Publiee, 1_150m, typeTransactionId: Location));
        await context.SaveChangesAsync();

        var page = await new AnnoncesAgenceRepository(context)
            .ListAnnoncesAsync(Contexte, SansFiltre with { Tri = tri }, CancellationToken.None);

        CollectionAssert.AreEqual(attendus, page.Annonces.Select(a => a.Id).ToArray());
    }

    [TestMethod]
    public async Task AgentCheckShouldRefuseAClientOrAnAgentOfAnotherAgency()
    {
        await using var context = await CreateSeededContextAsync();
        var repository = new AnnoncesAgenceRepository(context);

        Assert.IsTrue(await repository.IsAgentOfAgenceAsync(AgenceId, AgentId, CancellationToken.None));
        Assert.IsFalse(await repository.IsAgentOfAgenceAsync(AgenceId, ClientDeLAgenceId, CancellationToken.None));
        Assert.IsFalse(await repository.IsAgentOfAgenceAsync(AgenceId, AgentAutreAgenceId, CancellationToken.None));
    }

    [TestMethod]
    public async Task SimpleAgentContextShouldScopeListingsCountsAndIndicatorsToThatAgent()
    {
        await using var context = await CreateSeededContextAsync();
        var contexteAgent = new ContexteAnnoncesAgence(AgenceId, $"user-{AgentId}", DebutTrimestre, AgentId);

        var page = await new AnnoncesAgenceRepository(context).ListAnnoncesAsync(contexteAgent, SansFiltre, CancellationToken.None);

        CollectionAssert.AreEqual(new[] { 104, 103 }, page.Annonces.Select(a => a.Id).ToArray());
        Assert.AreEqual(2, page.Total);
        Assert.AreEqual(new CompteursAnnoncesAgence(2, 2, 0, 0, 0), page.Compteurs);
        Assert.AreEqual(new IndicateursAnnoncesAgence(2, 1, 0, 1), page.Indicateurs);
        Assert.IsTrue(page.Annonces.All(a => a.EstAnnonceDuGestionnaire));
    }

    [TestMethod]
    public async Task DraftVisibilityShouldScopeToOwnDraftsForSimpleAgentAndWholeAgencyForManager()
    {
        await using var context = await CreateSeededContextAsync();
        var brouillonAgent = Bien(110, AgentId, StatutAnnonce.Brouillon, null);
        brouillonAgent.Titre = "Brouillon de Claire";
        var brouillonAutreAgence = Bien(111, AgentAutreAgenceId, StatutAnnonce.Brouillon, null);
        brouillonAutreAgence.Titre = "Brouillon autre agence";
        context.Biens.AddRange(brouillonAgent, brouillonAutreAgence);
        await context.SaveChangesAsync();

        var repository = new AnnoncesAgenceRepository(context);
        var filtreBrouillons = SansFiltre with { Statut = StatutFiltreAnnonce.Brouillon };

        var contexteAgent = new ContexteAnnoncesAgence(AgenceId, $"user-{AgentId}", DebutTrimestre, AgentId);
        var pageAgent = await repository.ListAnnoncesAsync(contexteAgent, filtreBrouillons, CancellationToken.None);
        CollectionAssert.AreEqual(new[] { 110 }, pageAgent.Annonces.Select(a => a.Id).ToArray());
        Assert.AreEqual("Brouillon de Claire", pageAgent.Annonces[0].Titre);
        Assert.AreEqual(StatutAnnonce.Brouillon, pageAgent.Annonces[0].StatutPublication);
        Assert.IsTrue(pageAgent.Annonces[0].EstAnnonceDuGestionnaire);

        var pageGestionnaire = await repository.ListAnnoncesAsync(Contexte, filtreBrouillons, CancellationToken.None);
        CollectionAssert.AreEqual(new[] { 110, 101 }, pageGestionnaire.Annonces.Select(a => a.Id).ToArray());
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
        context.TypesTransaction.AddRange(new TypeTransactionEntity { Id = Vente, Libelle = "Vente" }, new TypeTransactionEntity { Id = Location, Libelle = "Location" });
        context.TypesBien.AddRange(new TypeBienEntity { Id = Maison, Libelle = "Maison" }, new TypeBienEntity { Id = Appartement, Libelle = "Appartement" });
        context.EtatsVente.AddRange(
            new EtatVenteEntity { Id = SousOption, Libelle = EtatsCommerciauxBien.SousOption },
            new EtatVenteEntity { Id = Vendu, Libelle = EtatsCommerciauxBien.Vendu },
            new EtatVenteEntity { Id = Archive, Libelle = ReferentielAnnoncesAgence.EtatVenteArchive });

        AddUser(context, GestionnaireId, AgenceId, "Noah", "Lambert", "role-agent", "role-gestionnaire");
        AddUser(context, AgentId, AgenceId, "Claire", "Renard", "role-agent");
        AddUser(context, ClientDeLAgenceId, AgenceId, "Emma", "Dubois", "role-client");
        AddUser(context, AgentAutreAgenceId, AutreAgenceId, "Autre", "Agent", "role-agent");

        var liege = Bien(100, GestionnaireId, StatutAnnonce.Publiee, 100_000m);
        (liege.Rue, liege.Localite, liege.CodePostal) = ("Quai de la Meuse", "Liège", "4000");
        var confidentiel = Bien(103, AgentId, StatutAnnonce.Publiee, 200_000m, Appartement, SousOption);
        (confidentiel.Rue, confidentiel.Localite, confidentiel.CodePostal, confidentiel.EstAdresseConfidentielle) = ("Rue secrète", "Namur", "5000", true);
        var venduCeTrimestre = Bien(104, AgentId, StatutAnnonce.Publiee, 300_000m, Maison, Vendu);
        (venduCeTrimestre.Localite, venduCeTrimestre.CodePostal, venduCeTrimestre.EtatCommercialModifieLeUtc) = ("Namur", "5000", DebutTrimestre.AddDays(32));
        var venduAvant = Bien(106, GestionnaireId, StatutAnnonce.RetireeParModeration, 500_000m, Maison, Vendu, Location);
        venduAvant.EtatCommercialModifieLeUtc = DebutTrimestre.AddDays(-1);
        var autreAgence = Bien(108, AgentAutreAgenceId, StatutAnnonce.Publiee, 1m);
        autreAgence.Titre = "Bien autre agence";

        context.Biens.AddRange(
            liege,
            Bien(101, GestionnaireId, StatutAnnonce.Brouillon, null),
            Bien(102, GestionnaireId, StatutAnnonce.Retiree, 900_000m),
            confidentiel,
            venduCeTrimestre,
            Bien(105, GestionnaireId, StatutAnnonce.Publiee, 400_000m, Maison, Archive, Location),
            venduAvant,
            Bien(107, ClientDeLAgenceId, StatutAnnonce.Publiee, 1m),
            autreAgence);
        context.Images.AddRange(
            new ImageEntity { Id = 1, BienId = 103, Ordre = 2, Chemin = "photo-2.jpg" },
            new ImageEntity { Id = 2, BienId = 103, Ordre = 1, Chemin = "photo-1.jpg" });

        await context.SaveChangesAsync();
        return context;
    }

    private static void AddUser(ApplicationDbContext context, int id, int agenceId, string prenom, string nom, params string[] roleIds)
    {
        string identityUserId = $"user-{id}";
        context.Users.Add(new ApplicationUser { Id = identityUserId, Email = $"{prenom}.{nom}@example.test".ToLowerInvariant() });
        context.Utilisateurs.Add(new UtilisateurEntity { Id = id, Prenom = prenom, Nom = nom, IdentityUserId = identityUserId, AgenceId = agenceId });
        context.UserRoles.AddRange(roleIds.Select(roleId => new IdentityUserRole<string> { UserId = identityUserId, RoleId = roleId }));
    }

    private static BienEntity Bien(
        int id,
        int annonceurId,
        StatutAnnonce statut,
        decimal? prix,
        int typeBienId = Maison,
        int? etatVenteId = null,
        int typeTransactionId = Vente) => new()
    {
        Id = id,
        Titre = $"Bien {id}",
        AnnonceurId = annonceurId,
        StatutPublication = statut,
        Prix = prix,
        TypeBienId = typeBienId,
        TypeTransactionId = typeTransactionId,
        EtatVenteId = etatVenteId,
    };
}
