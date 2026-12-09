namespace ImmoSphere.Infrastructure.Persistence.Entities;

public class NotaryAssociationEntity
{
    public Guid Id { get; set; }
    public int UtilisateurId { get; set; }
    public UtilisateurEntity Utilisateur { get; set; } = null!;
    public int NotaryId { get; set; }
    public NotaryEntity Notary { get; set; } = null!;
    public int BienId { get; set; }
    public BienEntity Bien { get; set; } = null!;
    public string? Message { get; set; }
    public int StatusId { get; set; }
    public NotaryAssociationStatusEntity Status { get; set; } = null!;
    public DateTime SubmittedAtUtc { get; set; }
}
