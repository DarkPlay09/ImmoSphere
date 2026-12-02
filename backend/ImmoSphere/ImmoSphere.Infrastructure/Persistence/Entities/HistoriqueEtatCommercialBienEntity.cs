namespace ImmoSphere.Infrastructure.Persistence.Entities;

public sealed class HistoriqueEtatCommercialBienEntity
{
    public long Id { get; set; }

    public int BienId { get; set; }
    public BienEntity Bien { get; set; } = null!;

    public int? AuteurId { get; set; }
    public UtilisateurEntity? Auteur { get; set; }

    public string? AncienEtat { get; set; }

    public string NouvelEtat { get; set; } = string.Empty;

    public DateOnly? AncienneDateFinOption { get; set; }

    public DateOnly? NouvelleDateFinOption { get; set; }

    public DateTime ModifieLeUtc { get; set; }
}