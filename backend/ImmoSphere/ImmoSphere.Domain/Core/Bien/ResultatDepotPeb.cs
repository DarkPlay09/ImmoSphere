namespace ImmoSphere.Domain.Core.Bien;

public sealed record ResultatDepotPeb(
    StatutDepotMediaBrouillon Statut,
    string? Chemin = null);
