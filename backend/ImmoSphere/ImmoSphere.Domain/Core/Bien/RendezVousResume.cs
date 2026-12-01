namespace ImmoSphere.Domain.Core.Bien;

public sealed record RendezVousResume(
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