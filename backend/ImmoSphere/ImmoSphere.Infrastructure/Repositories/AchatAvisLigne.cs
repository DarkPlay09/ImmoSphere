namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Projection SQL d'un achat : seules les colonnes affichées par la vignette, avec le prénom et le nom
/// du vendeur (le nom n'est jamais exposé tel quel, voir <see cref="Mappers.AchatAvisMapper"/>).
/// </summary>
public sealed class AchatAvisLigne
{
    public int VenteId { get; init; }
    public DateTime DateVente { get; init; }
    public int BienId { get; init; }
    public string TitreBien { get; init; } = string.Empty;
    public string? VilleBien { get; init; }
    public string? ImageBien { get; init; }
    public string? PrenomVendeur { get; init; }
    public string? NomVendeur { get; init; }
    public AvisVenteLigne? Avis { get; init; }
}

/// <summary>Projection SQL de l'avis publié pour une vente.</summary>
public sealed class AvisVenteLigne
{
    public int Id { get; init; }
    public int Note { get; init; }
    public string? Libelle { get; init; }
    public DateTime DatePublication { get; init; }
}
