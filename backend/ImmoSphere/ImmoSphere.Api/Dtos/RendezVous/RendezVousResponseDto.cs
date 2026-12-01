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
    string? NomDemandeur,
    string? PrenomAnnonceur = null,
    string? NomAnnonceur = null,
    string? ImagePrincipale = null,
    string? TypeBien = null,
    string? Localite = null,
    string? CodePostal = null,
    string? Rue = null,
    string? Numero = null,
    bool ModificationEnAttente = false);