namespace ImmoSphere.Domain.Core.Bien;

public sealed record ResultatAjoutPhotoBrouillon(
    StatutAjoutPhotoBrouillon Statut,
    PhotoBrouillon? Photo = null
);
