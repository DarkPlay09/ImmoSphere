namespace ImmoSphere.Infrastructure.Persistence.Entities;

public class NotaryEntity
{
    public int UserId { get; set; }
    public UtilisateurEntity User { get; set; } = null!;
    public int? ProvinceId { get; set; }
    public ProvinceEntity? Province { get; set; }
    public bool IsVerified { get; set; }
    public Guid? VerificationRequestId { get; set; }
    public string? Street { get; set; }
    public string? Number { get; set; }
    public string? Box { get; set; }
    public string? PostalCode { get; set; }
    public string? City { get; set; }
    public string? Description { get; set; }
    public ICollection<NotaryLanguageEntity> Languages { get; set; } = new List<NotaryLanguageEntity>();
}
