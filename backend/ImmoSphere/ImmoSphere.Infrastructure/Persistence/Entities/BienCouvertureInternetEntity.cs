namespace ImmoSphere.Infrastructure.Persistence.Entities;

public sealed class BienCouvertureInternetEntity
{
    internal const string StatutCouvertureDetectee = "couverture_detectee";

    public int BienId { get; set; }
    public BienEntity Bien { get; set; } = null!;
    public required string Operateur { get; set; }
    public required string Statut { get; set; }
    public string? TypeReseau { get; set; }
    public string? Technologie { get; set; }
    public decimal? DescendantMinMbps { get; set; }
    public decimal? DescendantMaxMbps { get; set; }
    public decimal? MontantMinMbps { get; set; }
    public decimal? MontantMaxMbps { get; set; }
    public DateTimeOffset VerifieLeUtc { get; set; }
}
