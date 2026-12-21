namespace ImmoSphere.Infrastructure.Persistence.Entities;

public sealed class HistoriqueConsultationBienEntity
{
    public int UtilisateurId { get; set; }
    public UtilisateurEntity Utilisateur { get; set; } = null!;

    public int BienId { get; set; }
    public BienEntity Bien { get; set; } = null!;

    public DateTime ConsulteLeUtc { get; set; }
}