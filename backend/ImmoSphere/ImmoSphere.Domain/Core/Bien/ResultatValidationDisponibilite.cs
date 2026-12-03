namespace ImmoSphere.Domain.Core.Bien;

public sealed record ResultatValidationDisponibilite(
    StatutGestionDisponibilite Statut,
    PlageHoraireVisite? Plage = null
);