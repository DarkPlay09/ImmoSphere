namespace ImmoSphere.Infrastructure.Persistence.Entities;

public class FavoriEntity
{
    public int UtilisateurId { get; set; }
    public UtilisateurEntity Utilisateur { get; set; } = null!;

    public int BienId { get; set; }
    public BienEntity Bien { get; set; } = null!;

    public DateTime? DateAjoutUtc { get; set; }
}