using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

/// <summary>Demandes de visite et rendez-vous d'une agence (UC26, US 26.4 et 26.5).</summary>
[TestClass]
public sealed class RendezVousAgenceRepositoryTest
{
    private const int AgenceId = 1;
    private const int AutreAgenceId = 2;
    private const int GestionnaireId = 10;
    private const int AgentId = 11;
    private const int ClientId = 12;
    private const int AgentAutreAgenceId = 20;

    private static readonly DateTime MaintenantUtc = new(2026, 10, 14, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FinSemaineUtc = new(2026, 10, 19, 0, 0, 0, DateTimeKind.Utc);
    private static readonly ContexteRendezVousAgence Contexte = new(
        AgenceId,
        $"user-{GestionnaireId}",
        new BornesTemporellesRendezVous(MaintenantUtc, FinSemaineUtc, null, null));
    private static readonly RechercheRendezVousAgence SansFiltre = new(null, null, null, null, null, 1, 50);

    [TestMethod]
    public async Task ListShouldOnlyReturnAppointmentsOfAgentsInTheAgency()
    {
        await using var context = await CreateSeededContextAsync();

        var page = await new RendezVousAgenceRepository(context).ListRendezVousAsync(Contexte, SansFiltre, CancellationToken.None);

        // Exclut le rendez-vous 600 de l'autre agence.
        CollectionAssert.AreEquivalent(new[] { 100, 200, 300, 400, 500 }, page.RendezVous.Select(r => r.Id).ToArray());
        Assert.AreEqual(5, page.Total);
        Assert.AreEqual(new CompteursRendezVousAgence(1, 1, 1, 1, 1, 1), page.Compteurs);
    }

    [TestMethod]
    [DataRow(StatutFiltreRendezVous.ATraiter, new[] { 100 })]
    [DataRow(StatutFiltreRendezVous.AVenir, new[] { 200 })]
    [DataRow(StatutFiltreRendezVous.Passes, new[] { 300 })]
    [DataRow(StatutFiltreRendezVous.Annules, new[] { 400 })]
    [DataRow(StatutFiltreRendezVous.Refuses, new[] { 500 })]
    public async Task StatusFilterShouldMatchEveryTab(StatutFiltreRendezVous statut, int[] attendus)
    {
        await using var context = await CreateSeededContextAsync();

        var page = await new RendezVousAgenceRepository(context).ListRendezVousAsync(
            Contexte, SansFiltre with { Statut = statut }, CancellationToken.None);

        CollectionAssert.AreEqual(attendus, page.RendezVous.Select(r => r.Id).ToArray());
    }

    [TestMethod]
    public async Task AgentFilterAndConfidentialAddressMaskingShouldApply()
    {
        await using var context = await CreateSeededContextAsync();

        var page = await new RendezVousAgenceRepository(context).ListRendezVousAsync(
            Contexte, SansFiltre with { AgentId = AgentId }, CancellationToken.None);

        var rdv = page.RendezVous.Single();
        Assert.AreEqual(200, rdv.Id);
        Assert.AreEqual("Claire", rdv.Agent.Prenom);
        Assert.IsFalse(rdv.EstAnnonceDuGestionnaire);
        Assert.IsNull(rdv.Bien.Rue, "La rue d'un bien à adresse confidentielle ne doit jamais fuiter.");
    }

    [TestMethod]
    public async Task SearchShouldMatchClientOrPropertyAndIgnoreConfidentialStreet()
    {
        await using var context = await CreateSeededContextAsync();
        var repo = new RendezVousAgenceRepository(context);

        var parClient = await repo.ListRendezVousAsync(Contexte, SansFiltre with { Texte = "dubois" }, CancellationToken.None);
        var parRueSecrete = await repo.ListRendezVousAsync(Contexte, SansFiltre with { Texte = "secrète" }, CancellationToken.None);

        Assert.AreEqual(5, parClient.Total);
        Assert.AreEqual(0, parRueSecrete.Total);
    }

    [TestMethod]
    public async Task CountPendingModificationsShouldOnlyCountOpenRequestsAwaitingAnAgentOfTheAgency()
    {
        await using var context = await CreateSeededContextAsync();
        var futur = MaintenantUtc.AddHours(12);
        context.DemandesModificationRendezVous.AddRange(
            Demande(1, 200, AgentId, StatutDemandeModificationRendezVous.EnAttente, futur),
            Demande(2, 100, GestionnaireId, StatutDemandeModificationRendezVous.EnAttente, futur),
            // Exclues : adressée au client, expirée, déjà traitée, autre agence.
            Demande(3, 100, ClientId, StatutDemandeModificationRendezVous.EnAttente, futur),
            Demande(4, 100, GestionnaireId, StatutDemandeModificationRendezVous.EnAttente, MaintenantUtc.AddMinutes(-1)),
            Demande(5, 300, GestionnaireId, StatutDemandeModificationRendezVous.Acceptee, futur),
            Demande(6, 600, AgentAutreAgenceId, StatutDemandeModificationRendezVous.EnAttente, futur));
        await context.SaveChangesAsync();

        int total = await new RendezVousAgenceRepository(context).CompterModificationsEnAttenteAsync(
            AgenceId, MaintenantUtc, CancellationToken.None);
        int totalAgent = await new RendezVousAgenceRepository(context).CompterModificationsEnAttenteAsync(
            AgenceId, MaintenantUtc, CancellationToken.None, AgentId);

        Assert.AreEqual(2, total);
        Assert.AreEqual(1, totalAgent);
    }

    [TestMethod]
    public async Task SimpleAgentContextShouldScopeAppointmentsCountsAndPropertiesToThatAgent()
    {
        await using var context = await CreateSeededContextAsync();
        var contexteAgent = Contexte with { IdentityUserId = $"user-{AgentId}", AgentId = AgentId };

        var page = await new RendezVousAgenceRepository(context).ListRendezVousAsync(contexteAgent, SansFiltre, CancellationToken.None);

        CollectionAssert.AreEqual(new[] { 200 }, page.RendezVous.Select(r => r.Id).ToArray());
        Assert.AreEqual(1, page.Total);
        Assert.AreEqual(new CompteursRendezVousAgence(0, 1, 0, 0, 0, 1), page.Compteurs);
        CollectionAssert.AreEqual(new[] { 2 }, page.Biens.Select(b => b.Id).ToArray());
        Assert.IsTrue(page.RendezVous.Single().EstAnnonceDuGestionnaire);
    }

    private static DemandeModificationRendezVousEntity Demande(
        int id, int rendezVousId, int destinataireId, StatutDemandeModificationRendezVous statut, DateTime expireLeUtc) => new()
    {
        Id = id,
        RendezVousId = rendezVousId,
        InitiateurId = ClientId,
        DestinataireId = destinataireId,
        Statut = statut,
        CreeLeUtc = MaintenantUtc.AddHours(-1),
        ExpireLeUtc = expireLeUtc,
    };

    private static async Task<ApplicationDbContext> CreateSeededContextAsync()
    {
        var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        context.Roles.AddRange(
            new IdentityRole(RoleNames.AgentGestionnaire) { Id = "role-gestionnaire" },
            new IdentityRole(RoleNames.AgentImmobilier) { Id = "role-agent" },
            new IdentityRole(RoleNames.Client) { Id = "role-client" });

        context.TypesTransaction.Add(new TypeTransactionEntity { Id = 1, Libelle = "Vente" });
        context.TypesBien.Add(new TypeBienEntity { Id = 1, Libelle = "Appartement" });
        context.PebBiens.Add(new PebBienEntity { Id = 1, Libelle = "B" });
        context.StatutsRendezVous.AddRange(
            new StatutRendezVousEntity { Id = 1, Libelle = StatutsRendezVous.Propose },
            new StatutRendezVousEntity { Id = 2, Libelle = StatutsRendezVous.Accepte },
            new StatutRendezVousEntity { Id = 3, Libelle = StatutsRendezVous.Refuse },
            new StatutRendezVousEntity { Id = 4, Libelle = StatutsRendezVous.Annule });

        AddUser(context, GestionnaireId, AgenceId, "Noah", "Lambert", "role-agent", "role-gestionnaire");
        AddUser(context, AgentId, AgenceId, "Claire", "Renard", "role-agent");
        AddUser(context, ClientId, null, "Emma", "Dubois", "role-client");
        AddUser(context, AgentAutreAgenceId, AutreAgenceId, "Autre", "Agent", "role-agent");

        context.Biens.AddRange(
            new BienEntity
            {
                Id = 1,
                Titre = "Appartement lumineux",
                Rue = "Quai de la Meuse",
                Numero = "48",
                CodePostal = "4000",
                Localite = "Liège",
                Prix = 285_000m,
                SurfaceHab = 94m,
                PebBienId = 1,
                TypeBienId = 1,
                TypeTransactionId = 1,
                AnnonceurId = GestionnaireId,
                EstAdresseConfidentielle = false,
            },
            new BienEntity
            {
                Id = 2,
                Titre = "Penthouse confidentiel",
                Rue = "Rue secrète",
                Numero = "9",
                CodePostal = "4000",
                Localite = "Liège",
                Prix = 490_000m,
                TypeBienId = 1,
                TypeTransactionId = 1,
                AnnonceurId = AgentId,
                EstAdresseConfidentielle = true,
            },
            new BienEntity
            {
                Id = 3,
                Titre = "Bien autre agence",
                TypeBienId = 1,
                TypeTransactionId = 1,
                AnnonceurId = AgentAutreAgenceId,
            });

        context.RendezVous.AddRange(
            new RendezVousEntity { Id = 100, BienId = 1, ProposeParId = ClientId, DateHeure = MaintenantUtc.AddDays(2), DureeMinutes = 30, StatutRendezVousId = 1 },
            new RendezVousEntity { Id = 200, BienId = 2, ProposeParId = ClientId, DateHeure = MaintenantUtc.AddDays(1), DureeMinutes = 45, StatutRendezVousId = 2 },
            new RendezVousEntity { Id = 300, BienId = 1, ProposeParId = ClientId, DateHeure = MaintenantUtc.AddDays(-5), DureeMinutes = 30, StatutRendezVousId = 2 },
            new RendezVousEntity { Id = 400, BienId = 1, ProposeParId = ClientId, DateHeure = MaintenantUtc.AddDays(3), DureeMinutes = 30, StatutRendezVousId = 4 },
            new RendezVousEntity { Id = 500, BienId = 1, ProposeParId = ClientId, DateHeure = MaintenantUtc.AddDays(4), DureeMinutes = 30, StatutRendezVousId = 3 },
            new RendezVousEntity { Id = 600, BienId = 3, ProposeParId = ClientId, DateHeure = MaintenantUtc.AddDays(2), DureeMinutes = 30, StatutRendezVousId = 1 });

        await context.SaveChangesAsync();
        return context;
    }

    private static void AddUser(ApplicationDbContext context, int id, int? agenceId, string prenom, string nom, params string[] roleIds)
    {
        string identityUserId = $"user-{id}";
        context.Users.Add(new ApplicationUser { Id = identityUserId, Email = $"{prenom}.{nom}@example.test".ToLowerInvariant() });
        context.Utilisateurs.Add(new UtilisateurEntity { Id = id, Prenom = prenom, Nom = nom, IdentityUserId = identityUserId, AgenceId = agenceId });
        context.UserRoles.AddRange(roleIds.Select(roleId => new IdentityUserRole<string> { UserId = identityUserId, RoleId = roleId }));
    }
}
