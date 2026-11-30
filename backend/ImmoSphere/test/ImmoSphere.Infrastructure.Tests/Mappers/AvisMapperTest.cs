using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Infrastructure.Mappers;
using ImmoSphere.Infrastructure.Repositories;

namespace ImmoSphere.Infrastructure.Tests.Mappers;

[TestClass]
public sealed class AvisMapperTest
{
    [TestMethod]
    public void LigneShouldBeMappedToDomainAvis()
    {
        AvisAgence avis = AvisMapper.AvisToDomain(Ligne("Marie", "Dupont"));

        Assert.AreEqual(12, avis.Id);
        Assert.AreEqual(4, avis.Note);
        Assert.AreEqual("Très bon suivi.", avis.Commentaire);
        Assert.AreEqual(new DateTime(2026, 9, 15, 9, 30, 0), avis.DatePublication);
    }

    [TestMethod]
    public void AuthorNameShouldBeFirstNameAndLastNameInitialOnly()
    {
        AvisAgence avis = AvisMapper.AvisToDomain(Ligne("Marie", "Dupont"));

        Assert.AreEqual("Marie D.", avis.NomAuteur);
        Assert.IsFalse(avis.NomAuteur.Contains("Dupont"));
    }

    [TestMethod]
    public void AuthorNameShouldTrimAndUppercaseTheInitial()
    {
        Assert.AreEqual("Jean-Marc V.", AvisMapper.AvisToDomain(Ligne("  Jean-Marc ", " van Damme ")).NomAuteur);
        Assert.AreEqual("Élodie É.", AvisMapper.AvisToDomain(Ligne("Élodie", "école")).NomAuteur);
    }

    [TestMethod]
    public void AuthorNameShouldKeepFirstNameWhenLastNameIsMissing()
    {
        Assert.AreEqual("Marie", AvisMapper.AvisToDomain(Ligne("Marie", "  ")).NomAuteur);
    }

    [TestMethod]
    public void AuthorNameShouldKeepInitialWhenFirstNameIsMissing()
    {
        Assert.AreEqual("D.", AvisMapper.AvisToDomain(Ligne(null, "Dupont")).NomAuteur);
    }

    [TestMethod]
    public void AuthorNameShouldBeEmptyWithoutAuthor()
    {
        Assert.AreEqual(string.Empty, AvisMapper.AvisToDomain(Ligne(null, null)).NomAuteur);
    }

    [TestMethod]
    public void MissingCommentShouldBecomeEmptyAndCommentShouldBeTrimmed()
    {
        Assert.AreEqual(string.Empty, AvisMapper.AvisToDomain(Ligne("Marie", "D", commentaire: null)).Commentaire);
        Assert.AreEqual("Bien.", AvisMapper.AvisToDomain(Ligne("Marie", "D", commentaire: "  Bien.  ")).Commentaire);
    }

    [TestMethod]
    public void UnspecifiedDateShouldBeMarkedAsUtcWithoutShift()
    {
        var date = new DateTime(2026, 9, 15, 9, 30, 0, DateTimeKind.Unspecified);

        AvisAgence avis = AvisMapper.AvisToDomain(Ligne("Marie", "D", date: date));

        Assert.AreEqual(DateTimeKind.Utc, avis.DatePublication.Kind);
        Assert.AreEqual(date.Ticks, avis.DatePublication.Ticks);
    }

    [TestMethod]
    public void UtcDateShouldStayUnchanged()
    {
        var date = new DateTime(2026, 9, 15, 9, 30, 0, DateTimeKind.Utc);

        AvisAgence avis = AvisMapper.AvisToDomain(Ligne("Marie", "D", date: date));

        Assert.AreEqual(date, avis.DatePublication);
        Assert.AreEqual(DateTimeKind.Utc, avis.DatePublication.Kind);
    }

    [TestMethod]
    public void LocalDateShouldBeConvertedToUtc()
    {
        var date = new DateTime(2026, 9, 15, 9, 30, 0, DateTimeKind.Local);

        AvisAgence avis = AvisMapper.AvisToDomain(Ligne("Marie", "D", date: date));

        Assert.AreEqual(date.ToUniversalTime(), avis.DatePublication);
        Assert.AreEqual(DateTimeKind.Utc, avis.DatePublication.Kind);
    }

    private static AvisLigne Ligne(
        string? prenom,
        string? nom,
        string? commentaire = "Très bon suivi.",
        DateTime? date = null) => new()
    {
        Id = 12,
        Note = 4,
        Libelle = commentaire,
        DatePublication = date ?? new DateTime(2026, 9, 15, 9, 30, 0, DateTimeKind.Utc),
        PrenomAuteur = prenom,
        NomAuteur = nom,
    };
}
