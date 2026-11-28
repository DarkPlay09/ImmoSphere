namespace ImmoSphere.Infrastructure.Persistence.Entities;

/// <summary>
/// Représente un panorama 360° d'une pièce d'un bien immobilier.
/// Le fichier lui-même est stocké hors de la base de données ; Chemin contient sa référence.
/// </summary>
public class Vue360Entity
{
    public int Id { get; set; }
    public string Libelle { get; set; } = string.Empty;
    public string Chemin { get; set; } = string.Empty;
    public int Ordre { get; set; }
    public string TexteAlternatif { get; set; } = string.Empty;
    public decimal? Surface { get; set; }

    public int BienId { get; set; }
    public BienEntity Bien { get; set; } = null!;
}
