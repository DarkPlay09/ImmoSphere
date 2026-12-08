namespace ImmoSphere.Infrastructure.Persistence.Entities;

// Association N-N entre un utilisateur et un bien pour une démarche d’achat.
public class DemarcheAchatEntity
{
    public int UtilisateurId { get; set; }
    public UtilisateurEntity Utilisateur { get; set; } = null!;

    public int BienId { get; set; }
    public BienEntity Bien { get; set; } = null!;
}
