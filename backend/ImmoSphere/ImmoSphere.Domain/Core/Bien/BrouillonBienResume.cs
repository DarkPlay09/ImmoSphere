namespace ImmoSphere.Domain.Core.Bien;

public sealed class BrouillonBienResume
{
    public int Id { get; init; }
    public string? Titre { get; init; }
    public int TypeBienId { get; init; }
    public string TypeBien { get; init; } = string.Empty;
    public int TypeTransactionId { get; init; }
    public string TypeTransaction { get; init; } = string.Empty;
    public decimal? Prix { get; init; }
    public string? Localite { get; init; }
    public string? ImagePrincipale { get; init; }
}
