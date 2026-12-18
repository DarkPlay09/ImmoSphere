namespace ImmoSphere.Domain.Core.Bien;

public sealed class DonneesCompletudeBrouillon
{
    public int TypeBienId { get; init; }
    public int TypeTransactionId { get; init; }
    public string? Titre { get; init; }
    public string? Description { get; init; }
    public string? Rue { get; init; }
    public string? Numero { get; init; }
    public string? CodePostal { get; init; }
    public string? Localite { get; init; }
    public decimal? Prix { get; init; }
    public decimal? SurfaceHabitable { get; init; }
    public decimal? SurfaceTerrain { get; init; }
    public decimal? ConsommationEnergie { get; init; }
    public string? NumeroPeb { get; init; }
    public string? CheminPeb { get; init; }
    public int? PebBienId { get; init; }
    public int? TypeChauffageId { get; init; }
    public string? EmailAnnonceur { get; init; }
    public string? TelephoneAnnonceur { get; init; }
    public int NombrePhotos { get; init; }
}
