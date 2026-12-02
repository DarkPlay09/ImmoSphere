namespace ImmoSphere.Infrastructure.Persistence.Entities;

public sealed class NotificationRendezVousEntity
{
    public long Id { get; set; }

    public int RendezVousId { get; set; }

    public int? DestinataireId { get; set; }

    public string Sujet { get; set; } = string.Empty;

    public string Contenu { get; set; } = string.Empty;

    public DateTime CreeLeUtc { get; set; }

    public DateTime ProchaineTentativeUtc { get; set; }

    public DateTime? EnvoyeLeUtc { get; set; }

    public int Tentatives { get; set; }

    public string? DerniereErreur { get; set; }
}