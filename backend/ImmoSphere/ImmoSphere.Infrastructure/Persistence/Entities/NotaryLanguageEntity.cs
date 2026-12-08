namespace ImmoSphere.Infrastructure.Persistence.Entities;

public class NotaryLanguageEntity
{
    public int NotaryId { get; set; }
    public NotaryEntity Notary { get; set; } = null!;
    public string Code { get; set; } = string.Empty;
}
