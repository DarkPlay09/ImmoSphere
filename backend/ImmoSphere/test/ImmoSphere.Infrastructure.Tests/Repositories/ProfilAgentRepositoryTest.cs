using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

/// <summary>Profil de l'agent connecté pour la page « Mon profil » de l'espace agence (UC26, US 26.10).</summary>
[TestClass]
public sealed class ProfilAgentRepositoryTest
{
    private const int AgenceId = 1;
    private const int AgentId = 10;
    private const int GestionnaireId = 11;
    private const int CollegueId = 12;
    private const int ClientSansAgenceId = 30;
    private const int StatutProposeId = 1;
    private const int StatutAccepteId = 2;

    private static readonly PeriodeMois Decembre = new(
        new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
        new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc));

    [TestMethod]
    public async Task AgentShouldGetHisIdentityAndTheAgencyIpiNumber()
    {
        await using var context = await CreateSeededContextAsync();

        var profil = await Lire(context, AgentId);

        Assert.AreEqual(
            new IdentiteAgent("Thomas", "Dupont", "user10@example.test", true, "+3242205870", "/photos/10.jpg", false),
            profil!.Identite);
        Assert.AreEqual(new AgenceDeLAgent(AgenceId, "Horizon Immo Liège", "508.214", "/logos/1.png"), profil.Agence);
    }

    [TestMethod]
    public async Task ManagerShouldBeRecognisedByHisIdentityRole()
    {
        await using var context = await CreateSeededContextAsync();

        var profil = await Lire(context, GestionnaireId);

        Assert.IsTrue(profil!.Identite.EstGestionnaire);
    }

    [TestMethod]
    public async Task StatsShouldOnlyCountTheAgentPublishedListingsAcceptedVisitsOfTheMonthAndRatedReviews()
    {
        await using var context = await CreateSeededContextAsync();

        var profil = await Lire(context, AgentId);

        Assert.AreEqual(new StatistiquesAgent(2, 2, 4.5, 2), profil!.Statistiques);
    }

    [TestMethod]
    public async Task AgentWithoutAnyDataShouldGetZeroCountsAndNoRating()
    {
        await using var context = await CreateSeededContextAsync();

        var profil = await Lire(context, GestionnaireId);

        Assert.AreEqual(new StatistiquesAgent(0, 0, null, 0), profil!.Statistiques);
    }

    [TestMethod]
    public async Task UserWithoutAgencyOrWithoutProfileShouldGetNull()
    {
        await using var context = await CreateSeededContextAsync();

        Assert.IsNull(await Lire(context, ClientSansAgenceId));
        Assert.IsNull(await new ProfilAgentRepository(context).GetProfilAsync("inconnu", Decembre, CancellationToken.None));
    }

    private static Task<ProfilAgent?> Lire(ApplicationDbContext context, int utilisateurId) =>
        new ProfilAgentRepository(context).GetProfilAsync($"user-{utilisateurId}", Decembre, CancellationToken.None);

    private static async Task<ApplicationDbContext> CreateSeededContextAsync()
    {
        var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        context.Roles.AddRange(
            new IdentityRole(RoleNames.AgentGestionnaire) { Id = "role-gestionnaire" },
            new IdentityRole(RoleNames.AgentImmobilier) { Id = "role-agent" });
        context.Agences.Add(new AgenceEntity { Id = AgenceId, Nom = "Horizon Immo Liège", NumeroIpi = "508.214", Logo = "/logos/1.png" });
        AddUser(context, AgentId, "Thomas", "Dupont", AgenceId, "role-agent");
        AddUser(context, GestionnaireId, "Claire", "Renard", AgenceId, "role-gestionnaire");
        AddUser(context, CollegueId, "Paul", "Martin", AgenceId, "role-agent");
        AddUser(context, ClientSansAgenceId, "Marie", "Lambert", null, null);
        var agent = context.Utilisateurs.Local.Single(u => u.Id == AgentId);
        agent.Telephone = "+3242205870";
        agent.PhotoProfil = "/photos/10.jpg";

        context.Biens.AddRange(
            Bien(100, AgentId, StatutAnnonce.Publiee),
            Bien(101, AgentId, StatutAnnonce.Publiee),
            Bien(102, AgentId, StatutAnnonce.Brouillon),
            Bien(103, AgentId, StatutAnnonce.Retiree),
            Bien(200, CollegueId, StatutAnnonce.Publiee));

        context.StatutsRendezVous.AddRange(
            new StatutRendezVousEntity { Id = StatutProposeId, Libelle = StatutsRendezVous.Propose },
            new StatutRendezVousEntity { Id = StatutAccepteId, Libelle = StatutsRendezVous.Accepte });
        context.RendezVous.AddRange(
            RendezVous(1, 100, StatutAccepteId, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)),
            RendezVous(2, 102, StatutAccepteId, new DateTime(2026, 12, 31, 22, 0, 0, DateTimeKind.Utc)),
            RendezVous(3, 100, StatutProposeId, new DateTime(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc)),
            RendezVous(4, 100, StatutAccepteId, new DateTime(2026, 11, 30, 23, 0, 0, DateTimeKind.Utc)),
            RendezVous(5, 100, StatutAccepteId, new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            RendezVous(6, 200, StatutAccepteId, new DateTime(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc)));

        context.Avis.AddRange(
            Avis(1, AgentId, 5),
            Avis(2, AgentId, 4),
            Avis(3, AgentId, null),
            Avis(4, CollegueId, 1));

        await context.SaveChangesAsync();
        return context;
    }

    private static void AddUser(ApplicationDbContext context, int id, string prenom, string nom, int? agenceId, string? roleId)
    {
        string identityUserId = $"user-{id}";
        context.Users.Add(new ApplicationUser { Id = identityUserId, Email = $"user{id}@example.test", EmailConfirmed = true });
        context.Utilisateurs.Add(new UtilisateurEntity
        {
            Id = id,
            Prenom = prenom,
            Nom = nom,
            IdentityUserId = identityUserId,
            AgenceId = agenceId,
        });
        if (roleId is not null)
        {
            context.UserRoles.Add(new IdentityUserRole<string> { UserId = identityUserId, RoleId = roleId });
        }
    }

    private static BienEntity Bien(int id, int annonceurId, StatutAnnonce statut) => new()
    {
        Id = id,
        Titre = $"Bien {id}",
        AnnonceurId = annonceurId,
        StatutPublication = statut,
    };

    private static RendezVousEntity RendezVous(int id, int bienId, int statutId, DateTime date) => new()
    {
        Id = id,
        BienId = bienId,
        StatutRendezVousId = statutId,
        DateHeure = date,
    };

    private static AvisEntity Avis(int id, int evalueId, int? note) => new()
    {
        Id = id,
        UtilisateurEvalueId = evalueId,
        NbEtoiles = note,
        DatePublication = new DateTime(2026, 10, 1, 9, 0, 0, DateTimeKind.Utc),
    };
}
