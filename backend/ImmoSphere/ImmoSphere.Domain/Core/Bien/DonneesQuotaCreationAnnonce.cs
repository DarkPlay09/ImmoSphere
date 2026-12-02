namespace ImmoSphere.Domain.Core.Bien;

public sealed record DonneesQuotaCreationAnnonce(
    bool EstMembreAgence,
    int NombreAnnoncesActives,
    string? NomAbonnementActif
);
