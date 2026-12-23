using System.Text.Json.Serialization;

namespace ImmoSphere.Api.Dtos.Biens;

public sealed class BrouillonBienDetailResponseDto
{
    public int Id { get; init; }
    public string StatutPublication { get; init; } = string.Empty;
    public string? Titre { get; init; }
    public string? Description { get; init; }
    public string? Rue { get; init; }
    public string? Numero { get; init; }
    public string? Boite { get; init; }
    public string? CodePostal { get; init; }
    public string? Localite { get; init; }
    public string? Region { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? IdentifiantAdresseBest { get; init; }
    public int? AnneeConstruction { get; init; }
    public decimal? ConsommationEnergie { get; init; }
    public string? NumeroPeb { get; init; }
    public string? CheminPeb { get; init; }
    public decimal? Prix { get; init; }
    public int? Etage { get; init; }
    public decimal? SurfaceHabitable { get; init; }
    public decimal? SurfaceJardin { get; init; }
    public decimal? SurfaceTerrain { get; init; }
    public decimal? SurfaceTerrasse { get; init; }
    public int? NombreChambres { get; init; }
    public int? NombreSallesDeBain { get; init; }
    public int? NombreToilettes { get; init; }
    public int? NombreEtages { get; init; }
    public bool? Garage { get; init; }
    public bool? Parking { get; init; }
    public bool? Jardin { get; init; }
    public bool? Terrasse { get; init; }
    public bool? Balcon { get; init; }
    public bool? Cave { get; init; }
    public bool? Grenier { get; init; }
    public bool? Ascenseur { get; init; }
    public bool? Piscine { get; init; }
    public bool? Cheminee { get; init; }
    public bool? AdresseConfidentielle { get; init; }
    public int TypeBienId { get; init; }
    public int TypeTransactionId { get; init; }
    public int? PebBienId { get; init; }
    public int? EtatId { get; init; }
    public int? EtatVenteId { get; init; }
    public int? TypeConfigurationId { get; init; }
    public int? ProvinceId { get; init; }
    public int? TypeChauffageId { get; init; }
    public string? AnnonceurNom { get; init; }
    public string? AnnonceurEmail { get; init; }
    public string? AnnonceurTelephone { get; init; }
    public bool EstProprietaire { get; init; }
}
