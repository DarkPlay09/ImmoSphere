using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Infrastructure.Repositories;

namespace ImmoSphere.Infrastructure.Mappers;

/// <summary>Projection SQL d'un achat et de son avis → modèles du domaine (UC13).</summary>
public static class AchatAvisMapper
{
    public static AchatAvis ToDomain(AchatAvisLigne ligne) => new()
    {
        VenteId = ligne.VenteId,
        DateVente = AvisMapper.EnUtc(ligne.DateVente),
        Bien = new BienAchete
        {
            Id = ligne.BienId,
            Titre = ligne.TitreBien,
            Ville = ligne.VilleBien,
            ImageUrl = ligne.ImageBien,
        },
        NomVendeur = AvisMapper.NomAffiche(ligne.PrenomVendeur, ligne.NomVendeur),
        Avis = ligne.Avis is null ? null : ToDomain(ligne.Avis),
    };

    public static AvisVente ToDomain(AvisVenteLigne ligne) => new()
    {
        Id = ligne.Id,
        Note = ligne.Note,
        Commentaire = ligne.Libelle?.Trim() ?? string.Empty,
        DatePublication = AvisMapper.EnUtc(ligne.DatePublication),
    };
}
