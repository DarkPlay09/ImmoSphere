namespace ImmoSphere.Domain.Core.Agence;

/// <summary>Onglets de la liste des rendez-vous de l'agence (UC26, US 26.4 et 26.5).</summary>
public enum StatutFiltreRendezVous
{
    /// <summary>Demandes de visite en attente de confirmation à venir (US 26.4).</summary>
    ATraiter,

    /// <summary>Visites confirmées à venir (US 26.5).</summary>
    AVenir,

    /// <summary>Visites dont l'horaire est dépassé (hors annulées et refusées).</summary>
    Passes,

    /// <summary>Visites annulées.</summary>
    Annules,

    /// <summary>Demandes refusées.</summary>
    Refuses,
}

/// <summary>Périodes prédéfinies du filtre de date (maquette 336:3806).</summary>
public enum PeriodeRendezVousAgence
{
    CetteSemaine,
    CeMois,
    MoisProchain,
}

/// <summary>
/// Filtres tels que reçus du client, avant validation par le service.
/// L'agence n'en fait jamais partie : elle vient de l'utilisateur connecté.
/// </summary>
public sealed record FiltresRendezVousAgence(
    string? Texte = null,
    int? AgentId = null,
    int? BienId = null,
    string? Statut = null,
    string? Periode = null,
    int? Page = null,
    int? TaillePage = null);

/// <summary>Critères validés, appliqués par la base.</summary>
public sealed record RechercheRendezVousAgence(
    string? Texte,
    int? AgentId,
    int? BienId,
    StatutFiltreRendezVous? Statut,
    PeriodeRendezVousAgence? Periode,
    int Page,
    int TaillePage);

/// <summary>Bornes temporelles calculées côté serveur pour les filtres et compteurs.</summary>
public sealed record BornesTemporellesRendezVous(
    DateTime MaintenantUtc,
    DateTime FinSemaineUtc,
    DateTime? DebutPeriodeUtc,
    DateTime? FinPeriodeUtc);

/// <summary>Contexte de lecture : l'agence et le périmètre viennent de la session, la date du serveur.</summary>
public sealed record ContexteRendezVousAgence(
    int AgenceId,
    string IdentityUserId,
    BornesTemporellesRendezVous Bornes,
    int? AgentId = null);

/// <summary>Bien concerné par le rendez-vous (la rue et le numéro restent masqués si l'adresse est confidentielle).</summary>
public sealed record BienRendezVousAgence(
    int Id,
    string Titre,
    string? ImagePrincipale,
    string? Rue,
    string? Numero,
    string? CodePostal,
    string? Localite,
    decimal? Prix,
    decimal? SurfaceHabitable,
    string? Peb,
    string TypeTransaction);

/// <summary>Client demandeur : uniquement les données affichées par la maquette.</summary>
public sealed record ClientRendezVousAgence(
    string Prenom,
    string Nom,
    string? Telephone,
    string? Email);

/// <summary>Agent responsable du bien : identifiant, nom et photo, aucune coordonnée privée.</summary>
public sealed record AgentRendezVousAgence(
    int Id,
    string Prenom,
    string Nom,
    string? Photo);

/// <summary>Choix du filtre « Tous les biens » pour l'agence.</summary>
public sealed record OptionBienRendezVousAgence(int Id, string Titre);

/// <summary>Demande de visite ou rendez-vous de l'agence vu par le gestionnaire.</summary>
public sealed record RendezVousAgence(
    int Id,
    DateTime DateHeureUtc,
    int? DureeMinutes,
    string Statut,
    bool ModificationEnAttente,
    bool EstAnnonceDuGestionnaire,
    BienRendezVousAgence Bien,
    ClientRendezVousAgence Client,
    AgentRendezVousAgence Agent);

/// <summary>Nombre de rendez-vous par onglet, avec la recherche et les autres filtres appliqués.</summary>
public sealed record CompteursRendezVousAgence(
    int ATraiter,
    int AVenir,
    int Passes,
    int Annules,
    int Refuses,
    int ConfirmesCetteSemaine)
{
    public static readonly CompteursRendezVousAgence Aucun = new(0, 0, 0, 0, 0, 0);
}

/// <summary>Une page des rendez-vous de l'agence, son total, ses compteurs et les biens concernés.</summary>
public sealed record PageRendezVousAgence(
    IReadOnlyList<RendezVousAgence> RendezVous,
    int Total,
    int Page,
    int TaillePage,
    CompteursRendezVousAgence Compteurs,
    IReadOnlyList<OptionBienRendezVousAgence> Biens);

/// <summary>Limites et codes stables de la liste des rendez-vous de l'agence.</summary>
public static class ReferentielRendezVousAgence
{
    public const int TaillePageParDefaut = 10;

    /// <summary>Taille maximale d'une page : une valeur plus grande est ramenée à cette limite.</summary>
    public const int TaillePageMax = 50;

    public const int LongueurMaxRecherche = 100;

    public static readonly IReadOnlyDictionary<string, StatutFiltreRendezVous> CodesStatut =
        new Dictionary<string, StatutFiltreRendezVous>
        {
            ["A_TRAITER"] = StatutFiltreRendezVous.ATraiter,
            ["A_VENIR"] = StatutFiltreRendezVous.AVenir,
            ["PASSES"] = StatutFiltreRendezVous.Passes,
            ["ANNULES"] = StatutFiltreRendezVous.Annules,
            ["REFUSES"] = StatutFiltreRendezVous.Refuses,
        };

    public static readonly IReadOnlyDictionary<string, PeriodeRendezVousAgence> CodesPeriode =
        new Dictionary<string, PeriodeRendezVousAgence>
        {
            ["CETTE_SEMAINE"] = PeriodeRendezVousAgence.CetteSemaine,
            ["CE_MOIS"] = PeriodeRendezVousAgence.CeMois,
            ["MOIS_PROCHAIN"] = PeriodeRendezVousAgence.MoisProchain,
        };
}
