using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Core.Bien;

public sealed class ConfigurationAnnonces
{
    public int LimiteParticulier { get; set; } = RegleAbonnementAgence.LimiteGratuiteParDefaut;
    public int LimiteAgenceParDefaut { get; set; } = RegleAbonnementAgence.LimiteGratuiteParDefaut;
    public int? PlafondAnnoncesPremium { get; set; } = RegleAbonnementAgence.PlafondPremiumParDefaut;
    public int NombrePhotosMaximum { get; set; } = 20;
    public long TaillePhotoMaximumOctets { get; set; } = 10 * 1024 * 1024;
    public string RepertoirePhotos { get; set; } = "uploads/biens";
    public int NombreVues360Maximum { get; set; } = 20;
    public long TailleVue360MaximumOctets { get; set; } = 30 * 1024 * 1024;
    public long TaillePebMaximumOctets { get; set; } = 10 * 1024 * 1024;
    public string RepertoireVues360 { get; set; } = "uploads/biens-360";
    public string RepertoirePeb { get; set; } = "uploads/peb";
    public int NombreDocumentsAdditionnelsMaximum { get; set; } = 20;
    public long TailleDocumentAdditionnelMaximumOctets { get; set; } = 10 * 1024 * 1024;
    public string RepertoireDocumentsAdditionnels { get; set; } = "uploads/documents-biens";
    public Dictionary<string, int> LimitesParAbonnement { get; set; } =
        new(StringComparer.OrdinalIgnoreCase);
}
