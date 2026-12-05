using System.Text.Json;
using ImmoSphere.Api.Dtos.Avis;
using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Api.Tests.Mappers;

[TestClass]
public sealed class AvisDtoMapperTest
{
    [TestMethod]
    public void PageShouldBeMappedToTheFrontContract()
    {
        AvisPageDto dto = AvisDtoMapper.ToDto(Page(4.7));

        Assert.AreEqual(4.7, dto.AverageRating);
        Assert.AreEqual(3, dto.ReviewCount);
        Assert.AreEqual(2, dto.Page);
        Assert.AreEqual(10, dto.PageSize);
        CollectionAssert.AreEqual(new[] { 5, 4, 3, 2, 1 }, dto.RatingDistribution.Select(r => r.Rating).ToArray());
        CollectionAssert.AreEqual(new[] { 2, 1, 0, 0, 0 }, dto.RatingDistribution.Select(r => r.Count).ToArray());

        AvisDto avis = dto.Reviews.Single();
        Assert.AreEqual(12, avis.Id);
        Assert.AreEqual("Marie D.", avis.AuthorName);
        Assert.AreEqual(5, avis.Rating);
        Assert.AreEqual("Très bon suivi.", avis.Comment);
        Assert.AreEqual(new DateTime(2026, 9, 15, 9, 30, 0, DateTimeKind.Utc), avis.PublishedAt);
    }

    [TestMethod]
    public void JsonShouldMatchAvisModelOfTheFront()
    {
        string json = JsonSerializer.Serialize(AvisDtoMapper.ToDto(Page(4.7)), JsonSerializerOptions.Web);

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        CollectionAssert.AreEqual(
            new[] { "averageRating", "reviewCount", "ratingDistribution", "page", "pageSize", "reviews" },
            root.EnumerateObject().Select(p => p.Name).ToArray());
        CollectionAssert.AreEqual(
            new[] { "rating", "count" },
            root.GetProperty("ratingDistribution")[0].EnumerateObject().Select(p => p.Name).ToArray());

        var review = root.GetProperty("reviews")[0];
        CollectionAssert.AreEqual(
            new[] { "id", "authorName", "rating", "comment", "publishedAt", "reportedByCurrentUser" },
            review.EnumerateObject().Select(p => p.Name).ToArray());
        Assert.AreEqual("2026-09-15T09:30:00Z", review.GetProperty("publishedAt").GetString());
        Assert.IsFalse(review.GetProperty("reportedByCurrentUser").GetBoolean());
    }

    [TestMethod]
    public void AverageShouldBeSerializedAsNullWithoutReviews()
    {
        string json = JsonSerializer.Serialize(AvisDtoMapper.ToDto(Page(null)), JsonSerializerOptions.Web);

        using var document = JsonDocument.Parse(json);
        Assert.AreEqual(JsonValueKind.Null, document.RootElement.GetProperty("averageRating").ValueKind);
    }

    private static PageAvis Page(double? moyenne) => new()
    {
        Resume = new ResumeAvis
        {
            NoteMoyenne = moyenne,
            NombreAvis = 3,
            Repartition =
            [
                new RepartitionNote(5, 2),
                new RepartitionNote(4, 1),
                new RepartitionNote(3, 0),
                new RepartitionNote(2, 0),
                new RepartitionNote(1, 0),
            ],
        },
        Page = 2,
        TaillePage = 10,
        Avis =
        [
            new AvisAgence
            {
                Id = 12,
                NomAuteur = "Marie D.",
                Note = 5,
                Commentaire = "Très bon suivi.",
                DatePublication = new DateTime(2026, 9, 15, 9, 30, 0, DateTimeKind.Utc),
            },
        ],
    };
}
