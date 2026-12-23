using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class DroitsGestionnaireBienTest
{
    [TestMethod]
    public async Task GestionnaireModifieAnnonceDUnAgentDeSonAgence_AgentSimpleEtAutreAgenceRefuses()
    {
        await using var db = CreerBase();
        SemerContexte(db);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var bienRepo = new BienRepository(db, NullLogger<BienRepository>.Instance);
        var adresseRepo = new AdresseBienRepository(db);
        var modif = NouvelleModification("Titre mis à jour");

        // Gestionnaire de l'agence 1 modifie l'annonce de l'agent 1 (même agence).
        var statutGestionnaire = await bienRepo.UpdateDraftAsync("id-gest-1", 100, modif, CancellationToken.None);
        Assert.AreEqual(StatutModificationBrouillonBien.Modifie, statutGestionnaire);
        Assert.IsNotNull(await adresseRepo.TrouverBienAsync("id-gest-1", 100, CancellationToken.None));

        // Agent simple de la même agence refusé sur l'annonce de son collègue.
        var statutCollegue = await bienRepo.UpdateDraftAsync("id-agent-1b", 100, modif, CancellationToken.None);
        Assert.AreEqual(StatutModificationBrouillonBien.Interdit, statutCollegue);
        Assert.IsNull(await adresseRepo.TrouverBienAsync("id-agent-1b", 100, CancellationToken.None));

        // Gestionnaire d'une autre agence refusé.
        var statutAutreAgence = await bienRepo.UpdateDraftAsync("id-gest-2", 100, modif, CancellationToken.None);
        Assert.AreEqual(StatutModificationBrouillonBien.Interdit, statutAutreAgence);
        Assert.IsNull(await adresseRepo.TrouverBienAsync("id-gest-2", 100, CancellationToken.None));
    }

    [TestMethod]
    public async Task GestionnaireModifieAnnonceDUnAgent_ProprietaireEtCoordonneesAgentInchanges()
    {
        await using var db = CreerBase();
        SemerContexte(db);
        await db.SaveChangesAsync();
        var agent = await db.Utilisateurs.SingleAsync(u => u.Id == 2);
        agent.Telephone = "+32 4 999 88 77";
        var agentUser = await db.Users.SingleAsync(u => u.Id == "id-agent-1a");
        agentUser.Email = "agent1a@agence.test";
        var gestionnaire = await db.Utilisateurs.SingleAsync(u => u.Id == 1);
        gestionnaire.Telephone = "+32 4 111 22 33";
        var gestUser = await db.Users.SingleAsync(u => u.Id == "id-gest-1");
        gestUser.Email = "gest1@agence.test";
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var bienRepo = new BienRepository(db, NullLogger<BienRepository>.Instance);

        var brouillon = await bienRepo.GetDraftAsync("id-gest-1", 100, CancellationToken.None);
        Assert.IsNotNull(brouillon);
        Assert.IsFalse(brouillon.EstProprietaire);
        Assert.AreEqual("Prenom2 Nom2", brouillon.AnnonceurNom);
        Assert.AreEqual("agent1a@agence.test", brouillon.AnnonceurEmail);
        Assert.AreEqual("+32 4 999 88 77", brouillon.AnnonceurTelephone);

        var statut = await bienRepo.UpdateDraftAsync("id-gest-1", 100, NouvelleModification("Titre corrigé"), CancellationToken.None);
        Assert.AreEqual(StatutModificationBrouillonBien.Modifie, statut);

        var bienApres = await db.Biens
            .AsNoTracking()
            .Include(b => b.Annonceur)
            .ThenInclude(a => a.IdentityUser)
            .SingleAsync(b => b.Id == 100);

        Assert.AreEqual(2, bienApres.AnnonceurId);
        Assert.AreEqual("Titre corrigé", bienApres.Titre);
        Assert.AreEqual("Prenom2", bienApres.Annonceur.Prenom);
        Assert.AreEqual("Nom2", bienApres.Annonceur.Nom);
        Assert.AreEqual("+32 4 999 88 77", bienApres.Annonceur.Telephone);
        Assert.AreEqual("agent1a@agence.test", bienApres.Annonceur.IdentityUser.Email);
    }

    [TestMethod]
    public async Task BienVendu_ModificationPublicationEtRetraitRefusesMemePourLeGestionnaire()
    {
        await using var db = CreerBase();
        SemerContexte(db);
        db.EtatsVente.Add(new EtatVenteEntity { Id = 3, Libelle = EtatsCommerciauxBien.Vendu });
        db.Biens.Add(new BienEntity
        {
            Id = 200,
            AnnonceurId = 2,
            TypeBienId = 1,
            TypeTransactionId = 1,
            StatutPublication = StatutAnnonce.Publiee,
            EtatVenteId = 3,
            Titre = "Bien vendu"
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var bienRepo = new BienRepository(db, NullLogger<BienRepository>.Instance);
        var modif = NouvelleModification("Tentative");

        Assert.AreEqual(
            StatutModificationBrouillonBien.BienVendu,
            await bienRepo.UpdateDraftAsync("id-gest-1", 200, modif, CancellationToken.None));
        Assert.AreEqual(
            StatutModificationBrouillonBien.BienVendu,
            await bienRepo.UpdateDraftAsync("id-agent-1a", 200, modif, CancellationToken.None));
        Assert.AreEqual(
            StatutPublicationAnnonce.EtatInvalide,
            await bienRepo.PublishAsync("id-gest-1", 200, DateTime.UtcNow, CancellationToken.None));
        Assert.AreEqual(
            StatutRetraitAnnonce.EtatInvalide,
            await bienRepo.WithdrawAsync("id-gest-1", 200, CancellationToken.None));
    }

    private static ApplicationDbContext CreerBase() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static ModificationBrouillonBien NouvelleModification(string titre) => new()
    {
        Titre = titre,
        TypeBienId = 1,
        TypeTransactionId = 1
    };

    private static void SemerContexte(ApplicationDbContext db)
    {
        db.Roles.AddRange(
            new IdentityRole { Id = "r-gest", Name = RoleNames.AgentGestionnaire, NormalizedName = RoleNames.AgentGestionnaire.ToUpperInvariant() },
            new IdentityRole { Id = "r-agent", Name = RoleNames.AgentImmobilier, NormalizedName = RoleNames.AgentImmobilier.ToUpperInvariant() });

        db.Agences.AddRange(
            new AgenceEntity { Id = 1, Nom = "Agence 1", Rue = "Rue 1", CodePostal = "4000", Localite = "Liège", Bce = "BE0111111111" },
            new AgenceEntity { Id = 2, Nom = "Agence 2", Rue = "Rue 2", CodePostal = "4000", Localite = "Liège", Bce = "BE0222222222" });

        AjouterMembre(db, 1, "id-gest-1", 1, "r-gest");
        AjouterMembre(db, 2, "id-agent-1a", 1, "r-agent");
        AjouterMembre(db, 3, "id-agent-1b", 1, "r-agent");
        AjouterMembre(db, 4, "id-gest-2", 2, "r-gest");

        db.TypesBien.Add(new TypeBienEntity { Id = 1, Libelle = "Maison" });
        db.TypesTransaction.Add(new TypeTransactionEntity { Id = 1, Libelle = "Vente" });
        db.EtatsVente.Add(new EtatVenteEntity { Id = 1, Libelle = EtatsCommerciauxBien.Disponible });

        db.Biens.Add(new BienEntity
        {
            Id = 100,
            AnnonceurId = 2,
            TypeBienId = 1,
            TypeTransactionId = 1,
            StatutPublication = StatutAnnonce.Brouillon,
            EtatVenteId = 1,
            Titre = "Annonce agent 1a"
        });
    }

    private static void AjouterMembre(ApplicationDbContext db, int id, string identityId, int agenceId, string roleId)
    {
        db.Users.Add(new ApplicationUser { Id = identityId, EmailConfirmed = true });
        db.UserRoles.Add(new IdentityUserRole<string> { UserId = identityId, RoleId = roleId });
        db.Utilisateurs.Add(new UtilisateurEntity
        {
            Id = id,
            IdentityUserId = identityId,
            AgenceId = agenceId,
            Nom = $"Nom{id}",
            Prenom = $"Prenom{id}"
        });
    }
}
