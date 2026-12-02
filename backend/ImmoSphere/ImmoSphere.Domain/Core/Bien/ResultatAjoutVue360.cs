namespace ImmoSphere.Domain.Core.Bien;

public sealed record ResultatAjoutVue360(
    StatutDepotMediaBrouillon Statut,
    Vue360Brouillon? Vue = null);
