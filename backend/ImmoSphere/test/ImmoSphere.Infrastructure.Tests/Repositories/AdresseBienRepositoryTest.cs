using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Connectivity;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class AdresseBienRepositoryTest
{
    private static readonly AdresseBelgeBest Adresse = new(
        "best/adresse/1", "Rue du Trou du Sart", "10", "2A", "5380", "Fernelmont", "Fernelmont", new(50.53, 4.96));

    [TestMethod]
    [DataRow(StatutAnnonce.Brouillon, false)]
    [DataRow(StatutAnnonce.Publiee, true)]
    public async Task EnregistreLAdresseDuBienEtSupprimeLaCouvertureDeLAdressePrecedente(
        StatutAnnonce statut, bool doitRelancerVerification)
    {
        await using var db = CreerBase();
        var profil = AjouterProfil(db);
        db.TypesBien.Add(new TypeBienEntity { Id = 1, Libelle = "Maison" });
        db.TypesTransaction.Add(new TypeTransactionEntity { Id = 1, Libelle = "Vente" });
        db.Biens.Add(new BienEntity
        {
            Id = 10, AnnonceurId = profil.Id, StatutPublication = statut,
            TypeBienId = 1, TypeTransactionId = 1, Rue = "Ancienne rue", AdresseLatitude = 50
        });
        db.CouverturesInternetBiens.Add(new BienCouvertureInternetEntity
        {
            BienId = 10, Operateur = "proximus", Statut = "couverture_detectee", DescendantMinMbps = 100
        });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var repository = new AdresseBienRepository(db);

        Assert.IsNull(await repository.TrouverBienAsync("autre-utilisateur", 10, CancellationToken.None));
        var bien = await repository.TrouverBienAsync("utilisateur-test", 10, CancellationToken.None);
        Assert.IsNotNull(bien);
        Assert.AreEqual(doitRelancerVerification, await repository.EnregistrerAsync(bien, Adresse, CancellationToken.None));
        db.ChangeTracker.Clear();

        var enregistre = await repository.TrouverBienAsync("utilisateur-test", 10, CancellationToken.None);
        Assert.AreEqual(Adresse.IdentifiantBest, enregistre?.IdentifiantAdresseBest);
        Assert.AreEqual("92138", enregistre?.CodeInsCommune);
        Assert.AreEqual("2A", enregistre?.Boite);
        Assert.AreEqual(50.53, enregistre?.AdresseLatitude);
        Assert.IsFalse(await db.CouverturesInternetBiens.AnyAsync());
        Assert.IsNotNull(enregistre);
        Assert.IsFalse(await repository.EnregistrerAsync(enregistre, Adresse, CancellationToken.None));
    }

    private static ApplicationDbContext CreerBase() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static UtilisateurEntity AjouterProfil(ApplicationDbContext db)
    {
        db.Users.Add(new ApplicationUser { Id = "utilisateur-test" });
        var profil = new UtilisateurEntity { Id = 1, IdentityUserId = "utilisateur-test", Nom = "Test", Prenom = "Local" };
        db.Utilisateurs.Add(profil);
        return profil;
    }
}
