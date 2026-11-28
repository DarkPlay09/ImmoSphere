namespace ImmoSphere.Api.Dtos.RendezVous;

public sealed record RendezVousResponseDto(
    int Id,
    int? BienId,
    string? TitreBien,
    int? DisponibiliteId,
    DateTime DateHeureUtc,
    int? DureeMinutes,
    string? Statut,
    string? PrenomDemandeur,
    string? NomDemandeur
);