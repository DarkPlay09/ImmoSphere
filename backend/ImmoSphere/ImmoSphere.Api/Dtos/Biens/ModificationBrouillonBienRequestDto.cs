using System.ComponentModel.DataAnnotations;

namespace ImmoSphere.Api.Dtos.Biens;

public sealed class ModificationBrouillonBienRequestDto
{
    [MaxLength(150)]
    public string? Titre { get; set; }

    public string? Description { get; set; }
    public string? Rue { get; set; }
    public string? Numero { get; set; }
    public string? Boite { get; set; }
    public string? CodePostal { get; set; }
    public string? Localite { get; set; }

    [Range(1, 9999)]
    public int? AnneeConstruction { get; set; }

    public decimal? ConsommationEnergie { get; set; }
    public string? NumeroPeb { get; set; }
    public decimal? Prix { get; set; }
    public int? Etage { get; set; }
    public decimal? SurfaceHabitable { get; set; }
    public decimal? SurfaceJardin { get; set; }
    public decimal? SurfaceTerrain { get; set; }
    public decimal? SurfaceTerrasse { get; set; }

    [Range(0, int.MaxValue)]
    public int? NombreChambres { get; set; }

    [Range(0, int.MaxValue)]
    public int? NombreSallesDeBain { get; set; }

    [Range(0, int.MaxValue)]
    public int? NombreToilettes { get; set; }

    [Range(0, int.MaxValue)]
    public int? NombreEtages { get; set; }

    public bool? Garage { get; set; }
    public bool? Parking { get; set; }
    public bool? Jardin { get; set; }
    public bool? Terrasse { get; set; }
    public bool? Balcon { get; set; }
    public bool? Cave { get; set; }
    public bool? Grenier { get; set; }
    public bool? Ascenseur { get; set; }
    public bool? Piscine { get; set; }
    public bool? Cheminee { get; set; }
    public bool? AdresseConfidentielle { get; set; }

    [Range(1, int.MaxValue)]
    public int TypeBienId { get; set; }

    [Range(1, int.MaxValue)]
    public int TypeTransactionId { get; set; }

    [Range(1, int.MaxValue)]
    public int? PebBienId { get; set; }

    [Range(1, int.MaxValue)]
    public int? EtatId { get; set; }

    [Range(1, int.MaxValue)]
    public int? EtatVenteId { get; set; }

    [Range(1, int.MaxValue)]
    public int? TypeConfigurationId { get; set; }

    [Range(1, int.MaxValue)]
    public int? ProvinceId { get; set; }

    [Range(1, int.MaxValue)]
    public int? TypeChauffageId { get; set; }
}
