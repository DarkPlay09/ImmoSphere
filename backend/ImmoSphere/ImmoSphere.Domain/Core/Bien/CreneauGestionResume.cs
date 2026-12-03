namespace ImmoSphere.Domain.Core.Bien;

public sealed record CreneauGestionResume(
    int Id,
    DateOnly Date,
    TimeOnly HeureDebut,
    TimeOnly? HeureFin,
    int DureeMinutes,
    EtatCreneauVisite Etat,
    bool PeutModifier,
    bool PeutSupprimer,
    int? RendezVousId = null,
    string? NomClient = null,
    string? TelephoneClient = null
);