namespace ImmoSphere.Domain.Core.Bien;

/// <summary>
/// Données du contrôle de quota à la publication : nombre d'annonces déjà publiées (par l'agence ou par le
/// particulier) et formule active de l'agence, la même que celle affichée sur la page Abonnement.
/// </summary>
public sealed record DonneesQuotaPublicationAnnonce(
    bool EstMembreAgence,
    int NombreAnnoncesPubliees,
    string? NomAbonnementActif
);
