namespace ImmoSphere.Domain.Core.Agence;

/// <summary>
/// Page « Mon profil » de l'espace agence (UC26, US 26.10) : l'agent connecté, son agence et ses chiffres.
/// Ouverte à tout agent rattaché à une agence, gestionnaire ou non.
/// </summary>
public sealed record ProfilAgent(IdentiteAgent Identite, AgenceDeLAgent Agence, StatistiquesAgent Statistiques);

/// <summary>Coordonnées de l'agent ; un seul numéro de téléphone existe dans le modèle.</summary>
public sealed record IdentiteAgent(
    string Prenom,
    string Nom,
    string Email,
    bool EmailVerifie,
    string? Telephone,
    string? Photo,
    bool EstGestionnaire,
    string? NumeroEntreprise = null,
    string? NumeroAgrement = null);

/// <summary>Agence de rattachement, telle que l'affiche la page « Informations de l'agence ».</summary>
public sealed record AgenceDeLAgent(int Id, string Nom, string? NumeroIpi, string? Logo);

/// <summary>
/// Chiffres de l'agent : annonces publiées, visites acceptées du mois en cours et note moyenne des avis reçus
/// (<c>null</c> sans avis noté).
/// </summary>
public sealed record StatistiquesAgent(int AnnoncesActives, int VisitesCeMois, double? NoteMoyenne, int NombreAvis);

/// <summary>Mois civil en cours, bornes en UTC (début inclus, fin exclue).</summary>
public sealed record PeriodeMois(DateTime DebutUtc, DateTime FinUtc)
{
    public static PeriodeMois Contenant(DateTimeOffset instant)
    {
        var debut = new DateTime(instant.UtcDateTime.Year, instant.UtcDateTime.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        return new PeriodeMois(debut, debut.AddMonths(1));
    }
}
