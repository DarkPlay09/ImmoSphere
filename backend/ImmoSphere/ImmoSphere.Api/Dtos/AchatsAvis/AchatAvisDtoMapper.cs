using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Api.Dtos.AchatsAvis;

/// <summary>Modèles du domaine → JSON des achats et de leurs avis (UC13).</summary>
public static class AchatAvisDtoMapper
{
    public static AchatAvisDto ToDto(AchatAvis achat) => new()
    {
        VenteId = achat.VenteId,
        PurchasedAt = achat.DateVente,
        Bien = new BienAchatDto
        {
            Id = achat.Bien.Id,
            Title = achat.Bien.Titre,
            City = achat.Bien.Ville,
            ImageUrl = achat.Bien.ImageUrl,
        },
        SellerName = achat.NomVendeur,
        Review = achat.Avis is null ? null : ToDto(achat.Avis),
    };

    public static AvisVenteDto ToDto(AvisVente avis) => new()
    {
        Id = avis.Id,
        Rating = avis.Note,
        Comment = avis.Commentaire,
        PublishedAt = avis.DatePublication,
    };
}
