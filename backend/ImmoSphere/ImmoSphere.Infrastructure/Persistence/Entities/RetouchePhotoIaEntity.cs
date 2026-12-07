using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Infrastructure.Persistence.Entities;

public sealed class RetouchePhotoIaEntity
{
    public Guid Id { get; set; }
    public int? PhotoSourceId { get; set; }
    public ImageEntity? PhotoSource { get; set; }
    public int? PhotoAccepteeId { get; set; }
    public ImageEntity? PhotoAcceptee { get; set; }
    public StatutRetouchePhotoIa Statut { get; set; } = StatutRetouchePhotoIa.EnAttente;
    public string? CloudinaryTacheId { get; set; }
    public string? CloudinaryAssetSourceId { get; set; }
    public DateTimeOffset CreeLeUtc { get; set; }
    public DateTimeOffset? ApercuExpireLeUtc { get; set; }
}
