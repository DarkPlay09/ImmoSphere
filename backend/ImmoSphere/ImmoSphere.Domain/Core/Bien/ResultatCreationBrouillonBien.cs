namespace ImmoSphere.Domain.Core.Bien;

public sealed record ResultatCreationBrouillonBien(
    StatutCreationBrouillonBien Statut,
    int? BienId = null,
    int? Limite = null,
    int? NombreActuel = null
);
