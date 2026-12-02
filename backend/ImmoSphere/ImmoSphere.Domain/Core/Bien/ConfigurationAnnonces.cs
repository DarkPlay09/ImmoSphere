namespace ImmoSphere.Domain.Core.Bien;

public sealed class ConfigurationAnnonces
{
    public int LimiteParticulier { get; set; } = 3;
    public int LimiteAgenceParDefaut { get; set; } = 20;
    public int NombrePhotosMaximum { get; set; } = 20;
    public long TaillePhotoMaximumOctets { get; set; } = 10 * 1024 * 1024;
    public string RepertoirePhotos { get; set; } = "uploads/biens";
    public Dictionary<string, int> LimitesParAbonnement { get; set; } =
        new(StringComparer.OrdinalIgnoreCase);
}
