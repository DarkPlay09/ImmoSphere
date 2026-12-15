namespace ImmoSphere.Infrastructure.Persistence.Entities;

public sealed class DocumentAdditionnelBienEntity
{
    public int Id { get; set; }
    public int BienId { get; set; }
    public BienEntity Bien { get; set; } = null!;
    public string Nom { get; set; } = string.Empty;
    public string Chemin { get; set; } = string.Empty;
    public string TypeMime { get; set; } = string.Empty;
    public long TailleOctets { get; set; }
    public int Ordre { get; set; }
}
