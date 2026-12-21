using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Api.Dtos.Avis;

/// <summary>Modèle du domaine → JSON du contrat <c>AvisPage</c> du front.</summary>
public static class AvisDtoMapper
{
    public static AvisPageDto ToDto(PageAvis page, IReadOnlySet<int>? avisSignales = null) => new()
    {
        AverageRating = page.Resume.NoteMoyenne,
        ReviewCount = page.Resume.NombreAvis,
        RatingDistribution = page.Resume.Repartition
            .Select(niveau => new RatingCountDto { Rating = niveau.Note, Count = niveau.Nombre })
            .ToList(),
        Page = page.Page,
        PageSize = page.TaillePage,
        Reviews = page.Avis.Select(avis => ToDto(avis, avisSignales)).ToList(),
    };

    public static AvisDto ToDto(
        AvisAgence avis,
        IReadOnlySet<int>? avisSignales = null) => new()
    {
        Id = avis.Id,
        AuthorName = avis.NomAuteur,
        Rating = avis.Note,
        Comment = avis.Commentaire,
        PublishedAt = avis.DatePublication,
        ReportedByCurrentUser = avisSignales?.Contains(avis.Id) ?? false,
        Reply = avis.Reponse is null
            ? null
            : new AvisReplyDto
            {
                Text = avis.Reponse.Texte,
                PublishedAt = avis.Reponse.DatePublication,
                ModifiedAt = avis.Reponse.DateModification,
            },
    };
}
