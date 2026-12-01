using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Api.Dtos.Avis;

/// <summary>Modèle du domaine → JSON du contrat <c>AvisPage</c> du front.</summary>
public static class AvisDtoMapper
{
    public static AvisPageDto ToDto(PageAvis page) => new()
    {
        AverageRating = page.Resume.NoteMoyenne,
        ReviewCount = page.Resume.NombreAvis,
        RatingDistribution = page.Resume.Repartition
            .Select(niveau => new RatingCountDto { Rating = niveau.Note, Count = niveau.Nombre })
            .ToList(),
        Page = page.Page,
        PageSize = page.TaillePage,
        Reviews = page.Avis.Select(ToDto).ToList(),
    };

    private static AvisDto ToDto(AvisAgence avis) => new()
    {
        Id = avis.Id,
        AuthorName = avis.NomAuteur,
        Rating = avis.Note,
        Comment = avis.Commentaire,
        PublishedAt = avis.DatePublication,
    };
}
