using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class AnnoncesAgenceActionsRepositoryTest
{
    [TestMethod]
    public async Task ReattribuerAgent_MetAJourAnnonceurConserveRendezVousEtReassigneDemandesEnAttente()
    {
        await using var db = CreerBase();
        SemerContexte(db);
        var visiteur = new UtilisateurEntity { Id = 99, IdentityUserId = "id-visiteur", Nom = "Client", Prenom = "Paul" };
        db.Users.Add(new ApplicationUser { Id = "id-visiteur", EmailConfirmed = true });
        db.Utilisateurs.Add(visiteur);
        db.StatutsRendezVous.Add(new StatutRendezVousEntity { Id = 1, Libelle = StatutsRendezVous.Accepte });
        db.StatutsDisponibilite.Add(new StatutDisponibiliteEntity { Id = 1, Libelle = StatutsDisponibilite.Reserve });
        db.Disponibilites.AddRange(
            new DisponibiliteEntity { Id = 50, BienId = 100, Date = new DateOnly(2026, 12, 22), Heure = new TimeOnly(10, 0), DureeMinutes = 30, StatutDisponibiliteId = 1 },
            new DisponibiliteEntity { Id = 51, BienId = 100, Date = new DateOnly(2026, 12, 23), Heure = new TimeOnly(14, 0), DureeMinutes = 30, StatutDisponibiliteId = 1 });
        db.RendezVous.Add(new RendezVousEntity
        {
            Id = 70, BienId = 100, DisponibiliteId = 50, ProposeParId = 99, StatutRendezVousId = 1,
            DateHeure = new DateTime(2026, 12, 22, 9, 0, 0, DateTimeKind.Utc), DureeMinutes = 30
        });
        db.DemandesModificationRendezVous.Add(new DemandeModificationRendezVousEntity
        {
            Id = 80, RendezVousId = 70, InitiateurId = 99, DestinataireId = 2,
            AncienneDisponibiliteId = 50, NouvelleDisponibiliteId = 51,
            AncienneDateHeureUtc = new DateTime(2026, 12, 22, 9, 0, 0, DateTimeKind.Utc), AncienneDureeMinutes = 30,
            NouvelleDateHeureUtc = new DateTime(2026, 12, 23, 13, 0, 0, DateTimeKind.Utc), NouvelleDureeMinutes = 30,
            CreeLeUtc = DateTime.UtcNow, ExpireLeUtc = DateTime.UtcNow.AddDays(2),
            Statut = StatutDemandeModificationRendezVous.EnAttente
        });
        db.NotificationsRendezVous.Add(new NotificationRendezVousEntity
        {
            Id = 90, RendezVousId = 70, DestinataireId = 2, Sujet = "Visite", Contenu = "Info",
            CreeLeUtc = DateTime.UtcNow, ProchaineTentativeUtc = DateTime.UtcNow, EnvoyeLeUtc = null
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var repo = new AnnoncesAgenceRepository(db);
        var statut = await repo.ReattribuerAgentAsync(1, 100, 3, CancellationToken.None);

        Assert.AreEqual(StatutReattributionAnnonceAgence.Reattribuee, statut);
        var bien = await db.Biens.SingleAsync(b => b.Id == 100);
        Assert.AreEqual(3, bien.AnnonceurId);
        Assert.AreEqual(1, await db.RendezVous.CountAsync(r => r.Id == 70 && r.BienId == 100));
        var demande = await db.DemandesModificationRendezVous.SingleAsync(d => d.Id == 80);
        Assert.AreEqual(3, demande.DestinataireId);
        var notif = await db.NotificationsRendezVous.SingleAsync(n => n.Id == 90);
        Assert.AreEqual(3, notif.DestinataireId);
    }

    [TestMethod]
    public async Task ReattribuerAgent_RefuseAgentAutreAgenceInactifOuBienHorsAgence()
    {
        await using var db = CreerBase();
        SemerContexte(db);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var repo = new AnnoncesAgenceRepository(db);

        Assert.AreEqual(
            StatutReattributionAnnonceAgence.AgentHorsAgence,
            await repo.ReattribuerAgentAsync(1, 100, 5, CancellationToken.None));
        Assert.AreEqual(
            StatutReattributionAnnonceAgence.AgentInactif,
            await repo.ReattribuerAgentAsync(1, 100, 4, CancellationToken.None));
        Assert.AreEqual(
            StatutReattributionAnnonceAgence.AnnonceIntrouvable,
            await repo.ReattribuerAgentAsync(2, 100, 5, CancellationToken.None));
    }

    [TestMethod]
    public async Task AnnulerVente_RemetBienDisponibleConserveVenteEtAvisEtRetireDeVendusRecents()
    {
        await using var db = CreerBase();
        SemerContexte(db);
        var acheteur = new UtilisateurEntity { Id = 88, IdentityUserId = "id-acheteur", Nom = "Dupont", Prenom = "Marie" };
        db.Users.Add(new ApplicationUser { Id = "id-acheteur", EmailConfirmed = true });
        db.Utilisateurs.Add(acheteur);
        db.Biens.Add(new BienEntity
        {
            Id = 200,
            AnnonceurId = 2,
            TypeBienId = 1,
            TypeTransactionId = 1,
            StatutPublication = StatutAnnonce.Publiee,
            EtatVenteId = 2,
            Titre = "Villa vendue",
            Prix = 350_000m,
            DatePublication = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc),
            EtatCommercialModifieLeUtc = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc)
        });
        db.Images.Add(new ImageEntity { Id = 10, BienId = 200, Chemin = "img/villa.jpg", Ordre = 0, TexteAlternatif = "Façade" });
        db.Ventes.Add(new VenteEntity { Id = 500, BienId = 200, AcheteurId = 88, VendeurId = 2, DateVente = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc) });
        db.Avis.Add(new AvisEntity { Id = 600, VenteId = 500, NbEtoiles = 5, Libelle = "Super suivi", DatePublication = new DateTime(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc) });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var agenceRepo = new AgenceRepository(db);
        var agenceAvant = await agenceRepo.FindByIdAsync(1, CancellationToken.None);
        Assert.IsNotNull(agenceAvant);
        Assert.IsTrue(agenceAvant.BiensVendusRecents.Any(b => b.Id == 200));

        var repo = new AnnoncesAgenceRepository(db);
        var maintenant = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);
        var statut = await repo.AnnulerVenteAsync(1, 200, 1, maintenant, CancellationToken.None);

        Assert.AreEqual(StatutAnnulationVenteAgence.Annulee, statut);
        var bien = await db.Biens.Include(b => b.EtatVente).SingleAsync(b => b.Id == 200);
        Assert.AreEqual(EtatsCommerciauxBien.Disponible, bien.EtatVente?.Libelle);
        Assert.AreEqual(StatutAnnonce.Publiee, bien.StatutPublication);
        Assert.AreEqual(1, await db.Images.CountAsync(i => i.BienId == 200));
        Assert.AreEqual(1, await db.Ventes.CountAsync(v => v.Id == 500));
        Assert.AreEqual(1, await db.Avis.CountAsync(a => a.Id == 600));
        Assert.AreEqual(1, await db.HistoriquesEtatsCommerciauxBiens.CountAsync(h => h.BienId == 200 && h.AncienEtat == EtatsCommerciauxBien.Vendu && h.NouvelEtat == EtatsCommerciauxBien.Disponible));

        var agenceApres = await agenceRepo.FindByIdAsync(1, CancellationToken.None);
        Assert.IsNotNull(agenceApres);
        Assert.IsFalse(agenceApres.BiensVendusRecents.Any(b => b.Id == 200));
        Assert.IsTrue(agenceApres.BiensDisponibles.Any(b => b.Id == 200));

        // Une revente ultérieure du même bien reste possible (aucune contrainte d'unicité sur BienId).
        db.Ventes.Add(new VenteEntity { Id = 501, BienId = 200, AcheteurId = 88, VendeurId = 2, DateVente = maintenant.AddDays(10) });
        await db.SaveChangesAsync();
        Assert.AreEqual(2, await db.Ventes.CountAsync(v => v.BienId == 200));
    }

    [TestMethod]
    public async Task AnnulerVente_RefuseBienNonVenduOuHorsAgence()
    {
        await using var db = CreerBase();
        SemerContexte(db);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var repo = new AnnoncesAgenceRepository(db);
        var maintenant = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);

        Assert.AreEqual(
            StatutAnnulationVenteAgence.BienNonVendu,
            await repo.AnnulerVenteAsync(1, 100, 1, maintenant, CancellationToken.None));
        Assert.AreEqual(
            StatutAnnulationVenteAgence.AnnonceIntrouvable,
            await repo.AnnulerVenteAsync(2, 100, 1, maintenant, CancellationToken.None));
    }

    private static ApplicationDbContext CreerBase() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static void SemerContexte(ApplicationDbContext db)
    {
        db.Roles.AddRange(
            new IdentityRole { Id = "r-gest", Name = RoleNames.AgentGestionnaire, NormalizedName = RoleNames.AgentGestionnaire.ToUpperInvariant() },
            new IdentityRole { Id = "r-agent", Name = RoleNames.AgentImmobilier, NormalizedName = RoleNames.AgentImmobilier.ToUpperInvariant() });

        db.Agences.AddRange(
            new AgenceEntity { Id = 1, Nom = "Agence 1" },
            new AgenceEntity { Id = 2, Nom = "Agence 2" });

        AjouterMembre(db, 1, "id-gest-1", 1, "r-gest", true);
        AjouterMembre(db, 2, "id-agent-1a", 1, "r-agent", true);
        AjouterMembre(db, 3, "id-agent-1b", 1, "r-agent", true);
        AjouterMembre(db, 4, "id-agent-1c-inactif", 1, "r-agent", false);
        AjouterMembre(db, 5, "id-agent-2", 2, "r-agent", true);

        db.TypesBien.Add(new TypeBienEntity { Id = 1, Libelle = "Maison" });
        db.TypesTransaction.Add(new TypeTransactionEntity { Id = 1, Libelle = "Vente" });
        db.EtatsVente.AddRange(
            new EtatVenteEntity { Id = 1, Libelle = EtatsCommerciauxBien.Disponible },
            new EtatVenteEntity { Id = 2, Libelle = EtatsCommerciauxBien.Vendu });

        db.Biens.Add(new BienEntity
        {
            Id = 100,
            AnnonceurId = 2,
            TypeBienId = 1,
            TypeTransactionId = 1,
            StatutPublication = StatutAnnonce.Publiee,
            EtatVenteId = 1,
            Titre = "Maison de test"
        });
    }

    private static void AjouterMembre(ApplicationDbContext db, int id, string identityId, int agenceId, string roleId, bool actif)
    {
        db.Users.Add(new ApplicationUser { Id = identityId, EmailConfirmed = actif });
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
