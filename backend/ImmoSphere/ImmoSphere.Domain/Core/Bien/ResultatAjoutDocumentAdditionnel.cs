namespace ImmoSphere.Domain.Core.Bien;

public sealed record ResultatAjoutDocumentAdditionnel(
    StatutDepotMediaBrouillon Statut,
    DocumentAdditionnelBrouillon? Document = null);
