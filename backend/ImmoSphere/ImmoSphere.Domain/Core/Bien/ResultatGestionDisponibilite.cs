namespace ImmoSphere.Domain.Core.Bien;

public sealed record ResultatGestionDisponibilite(
    StatutGestionDisponibilite Statut,
    CalendrierDisponibilitesResume? Calendrier = null,
    CreneauGestionResume? Creneau = null,
    IReadOnlyList<int>? CreneauxEnConflit = null
);