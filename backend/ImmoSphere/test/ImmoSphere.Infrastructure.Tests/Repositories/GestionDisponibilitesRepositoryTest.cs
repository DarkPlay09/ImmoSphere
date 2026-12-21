using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class GestionDisponibilitesRepositoryTest
{
    private static readonly DateTimeOffset Maintenant = new(2026, 12, 20, 9, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public async Task AgentAjouteCreneauValide_RefusePasseChevauchementCrossBienEtAutreAgent()
    {
        await using var db = CreerBase();
        SemerContexte(db);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var repo = new GestionDisponibilitesRepository(db, new FixedTimeProvider(Maintenant));
        var demain = new DateOnly(2026, 12, 21);

        // Création valide sur son annonce 100.
        var cree = await repo.AjouterAsync("id-agent-1", 100, demain, new TimeOnly(10, 0), new TimeOnly(10, 30));
        Assert.AreEqual(StatutGestionDisponibilite.Cree, cree.Statut);
        Assert.IsNotNull(cree.Creneau);

        // Créneau dans le passé refusé.
        var passe = await repo.AjouterAsync("id-agent-1", 100, new DateOnly(2026, 12, 19), new TimeOnly(10, 0), new TimeOnly(10, 30));
        Assert.AreEqual(StatutGestionDisponibilite.CreneauPasse, passe.Statut);

        // Durée hors bornes (< 15 min) refusée.
        var duree = await repo.AjouterAsync("id-agent-1", 100, demain, new TimeOnly(11, 0), new TimeOnly(11, 10));
        Assert.AreEqual(StatutGestionDisponibilite.DureeInvalide, duree.Statut);

        // Chevauchement sur le même bien refusé.
        var chevaucheMemeBien = await repo.AjouterAsync("id-agent-1", 100, demain, new TimeOnly(10, 15), new TimeOnly(10, 45));
        Assert.AreEqual(StatutGestionDisponibilite.Chevauchement, chevaucheMemeBien.Statut);

        // Chevauchement sur un AUTRE bien du même agent également refusé (KAN-455).
        var chevaucheAutreBien = await repo.AjouterAsync("id-agent-1", 101, demain, new TimeOnly(10, 15), new TimeOnly(10, 45));
        Assert.AreEqual(StatutGestionDisponibilite.Chevauchement, chevaucheAutreBien.Statut);

        // Un autre utilisateur (même gestionnaire) ne peut pas créer un créneau sur le bien d'un autre agent.
        var interdit = await repo.AjouterAsync("id-agent-2", 100, demain, new TimeOnly(14, 0), new TimeOnly(14, 30));
        Assert.AreEqual(StatutGestionDisponibilite.Interdit, interdit.Statut);
    }

    [TestMethod]
    public async Task AgentSupprimeCreneauLibreMaisPasCreneauReserve()
    {
        await using var db = CreerBase();
        SemerContexte(db);
        var demain = new DateOnly(2026, 12, 21);
        db.Disponibilites.AddRange(
            new DisponibiliteEntity { Id = 10, BienId = 100, Date = demain, Heure = new TimeOnly(10, 0), DureeMinutes = 30, StatutDisponibiliteId = 1 },
            new DisponibiliteEntity { Id = 11, BienId = 100, Date = demain, Heure = new TimeOnly(11, 0), DureeMinutes = 30, StatutDisponibiliteId = 2 });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var repo = new GestionDisponibilitesRepository(db, new FixedTimeProvider(Maintenant));

        var supprime = await repo.SupprimerAsync("id-agent-1", 100, 10);
        Assert.AreEqual(StatutGestionDisponibilite.Supprime, supprime.Statut);

        var reserve = await repo.SupprimerAsync("id-agent-1", 100, 11);
        Assert.AreEqual(StatutGestionDisponibilite.CreneauNonLibre, reserve.Statut);
    }

    private static ApplicationDbContext CreerBase() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static void SemerContexte(ApplicationDbContext db)
    {
        db.Users.AddRange(
            new ApplicationUser { Id = "id-agent-1", EmailConfirmed = true },
            new ApplicationUser { Id = "id-agent-2", EmailConfirmed = true });
        db.Utilisateurs.AddRange(
            new UtilisateurEntity { Id = 1, IdentityUserId = "id-agent-1", Nom = "Renard", Prenom = "Claire" },
            new UtilisateurEntity { Id = 2, IdentityUserId = "id-agent-2", Nom = "Lambert", Prenom = "Noah" });
        db.TypesBien.Add(new TypeBienEntity { Id = 1, Libelle = "Maison" });
        db.TypesTransaction.Add(new TypeTransactionEntity { Id = 1, Libelle = "Vente" });
        db.EtatsVente.Add(new EtatVenteEntity { Id = 1, Libelle = EtatsCommerciauxBien.Disponible });
        db.StatutsDisponibilite.AddRange(
            new StatutDisponibiliteEntity { Id = 1, Libelle = StatutsDisponibilite.Libre },
            new StatutDisponibiliteEntity { Id = 2, Libelle = StatutsDisponibilite.Reserve },
            new StatutDisponibiliteEntity { Id = 3, Libelle = StatutsDisponibilite.Retire });
        db.Biens.AddRange(
            new BienEntity { Id = 100, AnnonceurId = 1, TypeBienId = 1, TypeTransactionId = 1, StatutPublication = StatutAnnonce.Publiee, EtatVenteId = 1, Titre = "Bien 1" },
            new BienEntity { Id = 101, AnnonceurId = 1, TypeBienId = 1, TypeTransactionId = 1, StatutPublication = StatutAnnonce.Publiee, EtatVenteId = 1, Titre = "Bien 2" });
    }

    private sealed class FixedTimeProvider(DateTimeOffset maintenant) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => maintenant;
    }
}
