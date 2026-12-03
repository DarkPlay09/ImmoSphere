namespace ImmoSphere.Domain.Core.Bien;

public sealed record CalendrierDisponibilitesResume(
    int BienId,
    string? Titre,
    decimal? Prix,
    string? Localite,
    string? CodePostal,
    string? Rue,
    string? Numero,
    string? ImagePrincipale,
    string? TypeTransaction,
    int? NombreChambres,
    decimal? SurfaceHabitable,
    string? Peb,
    string NomAnnonceur,
    string StatutPublication,
    string? EtatCommercial,
    bool PeutAjouter,
    bool VisibleAuxClients,
    IReadOnlyList<CreneauGestionResume> Creneaux
);