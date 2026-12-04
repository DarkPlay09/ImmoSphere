using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

/// <summary>Avis de l'agence vus par son gestionnaire (UC26, US 26.6) : agence, recherche, pagination et bien vendu.</summary>
[TestClass]
public sealed class AvisGestionAgenceRepositoryTest
{
    private const int AgenceId = 1;
    private const int AgentId = 10;
    private const int AgentAutreAgenceId = 20;
    private const int MarieId = 30;
    private const int JohnId = 31;
    private const int AvisVenteId = 1;
    private const int AvisRecentId = 2;
    private const int AvisNonNoteId = 3;
    private const int AvisAutreAgenceId = 4;
    private const int AvisAncienId = 5;

    [TestMethod]
    public async Task SearchShouldOnlyReturnTheRatedReviewsOfTheAgencyFromTheMostRecent()
    {
        await using var context = await CreateSeededContextAsync();

        var resultat = await Rechercher(context, new RechercheAvisAgence(null, 0, 10));

        Assert.AreEqual(3, resultat.Total);
        CollectionAssert.AreEqual(new[] { AvisRecentId, AvisVenteId, AvisAncienId }, resultat.Avis.Select(a => a.Avis.Id).ToArray());
    }

    [TestMethod]
    public async Task ReviewLinkedToASaleShouldCarryThePropertyTypeCodeAndLocality()
    {
        await using var context = await CreateSeededContextAsync();

        var resultat = await Rechercher(context, new RechercheAvisAgence(null, 0, 10));

        var avecVente = resultat.Avis.Single(a => a.Avis.Id == AvisVenteId);
        Assert.AreEqual(new BienVenduAvis("APPARTEMENT", "Liège"), avecVente.BienVendu);
        Assert.AreEqual("Marie D.", avecVente.Avis.NomAuteur);
        Assert.IsNull(resultat.Avis.Single(a => a.Avis.Id == AvisRecentId).BienVendu);
    }

    [TestMethod]
    [DataRow("MARIE", AvisVenteId)]
    [DataRow("réactive", AvisRecentId)]
    [DataRow("liège", AvisVenteId)]
    public async Task SearchShouldMatchFirstNameCommentOrLocalityIgnoringCase(string texte, int attendu)
    {
        await using var context = await CreateSeededContextAsync();

        var resultat = await Rechercher(context, new RechercheAvisAgence(texte, 0, 10));

        Assert.AreEqual(1, resultat.Total);
        Assert.AreEqual(attendu, resultat.Avis.Single().Avis.Id);
    }

    [TestMethod]
    public async Task SearchShouldNeverMatchTheHiddenLastName()
    {
        await using var context = await CreateSeededContextAsync();

        var resultat = await Rechercher(context, new RechercheAvisAgence("dupont", 0, 10));

        Assert.AreEqual(0, resultat.Total);
    }

    [TestMethod]
    public async Task PaginationShouldSkipThePreviousPagesAndKeepTheTotal()
    {
        await using var context = await CreateSeededContextAsync();

        var deuxiemePage = await Rechercher(context, new RechercheAvisAgence(null, 2, 2));
        var auDela = await Rechercher(context, new RechercheAvisAgence(null, 4, 2));

        CollectionAssert.AreEqual(new[] { AvisAncienId }, deuxiemePage.Avis.Select(a => a.Avis.Id).ToArray());
        Assert.AreEqual((3, 0), (auDela.Total, auDela.Avis.Count));
    }

    private static Task<ResultatRechercheAvis> Rechercher(ApplicationDbContext context, RechercheAvisAgence recherche) =>
        new AvisGestionAgenceRepository(context).RechercherAsync(AgenceId, recherche, CancellationToken.None);

    private static async Task<ApplicationDbContext> CreateSeededContextAsync()
    {
        var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        context.Utilisateurs.AddRange(
            Utilisateur(AgentId, "Claire", "Renard", AgenceId),
            Utilisateur(AgentAutreAgenceId, "Autre", "Agent", 2),
            Utilisateur(MarieId, "Marie", "Dupont", null),
            Utilisateur(JohnId, "John", "Doe", null));
        context.TypesBien.Add(new TypeBienEntity { Id = 1, Libelle = "Appartement" });
        context.Biens.Add(new BienEntity
        {
            Id = 100, Titre = "Appartement", Localite = " Liège ", TypeBienId = 1, AnnonceurId = AgentId,
            StatutPublication = StatutAnnonce.Publiee,
        });
        context.Ventes.Add(new VenteEntity { Id = 50, BienId = 100, AcheteurId = MarieId, VendeurId = AgentId, DateVente = Date(8) });

        context.Avis.AddRange(
            Avis(AvisVenteId, AgentId, MarieId, 5, "Très bon accompagnement.", Date(9), venteId: 50),
            Avis(AvisRecentId, AgentId, JohnId, 4, "Équipe réactive.", Date(10)),
            Avis(AvisNonNoteId, AgentId, JohnId, null, "Sans note.", Date(11)),
            Avis(AvisAutreAgenceId, AgentAutreAgenceId, JohnId, 1, "Autre agence.", Date(11)),
            Avis(AvisAncienId, AgentId, JohnId, 3, "Correct.", Date(1)));

        await context.SaveChangesAsync();
        return context;
    }

    private static DateTime Date(int mois) => new(2026, mois, 15, 9, 0, 0, DateTimeKind.Utc);

    private static UtilisateurEntity Utilisateur(int id, string prenom, string nom, int? agenceId) => new()
    {
        Id = id,
        Prenom = prenom,
        Nom = nom,
        IdentityUserId = $"user-{id}",
        AgenceId = agenceId,
    };

    private static AvisEntity Avis(int id, int evalueId, int auteurId, int? note, string libelle, DateTime date, int? venteId = null) => new()
    {
        Id = id,
        UtilisateurEvalueId = evalueId,
        AuteurId = auteurId,
        NbEtoiles = note,
        Libelle = libelle,
        DatePublication = date,
        VenteId = venteId,
    };
}
