namespace ImmoSphere.Domain.Core.Bien;

public sealed record MesBiensEtatCommercialResume(
    int Id,
    string Titre,
    decimal? Prix,
    string? Localite,
    string TypeTransaction,
    string StatutPublication,
    string? EtatCommercial,
    DateOnly? DateFinOption,
    string? ImagePrincipale
);