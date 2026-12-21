using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Domain.Core.Agence;

/// <summary>Statut d'une souscription exposée dans l'espace de gestion de l'agence.</summary>
public enum StatutSouscriptionAgence
{
    Actif,
    Resilie,
}

/// <summary>Fonctionnalités accordées au compte selon son abonnement actif (A1, A3, A4).</summary>
public sealed record FonctionnalitesAbonnement(
    bool AnnoncesIllimitees,
    bool RetouchePhotoIa,
    bool Visites360 = true);

/// <summary>
/// Abonnement de l'agence vu par son gestionnaire (UC26, US 26.7 + UC24).
/// <see cref="Souscription"/> vaut <c>null</c> si aucun membre de l'agence n'a de souscription en cours (active ou résiliée).
/// <see cref="LimiteAnnonces"/> vaut <c>null</c> lorsque les annonces sont illimitées (formule Premium).
/// </summary>
public sealed record AbonnementAgence(
    SouscriptionAgence? Souscription,
    int? LimiteAnnonces,
    CapacitesAgence Capacites,
    FonctionnalitesAbonnement? Fonctionnalites = null,
    int LimiteGratuite = RegleAbonnementAgence.LimiteGratuiteParDefaut)
{
    public FonctionnalitesAbonnement FonctionnalitesEffectives =>
        Fonctionnalites ?? new FonctionnalitesAbonnement(LimiteAnnonces is null, false, true);
}

/// <summary>
/// Souscription (table <c>souscription</c>) d'un membre de l'agence à une formule (table <c>abonnement</c>) :
/// nom et durée en jours de la formule, dates de la période en cours et statut.
/// </summary>
public sealed record SouscriptionAgence(
    string NomFormule,
    int? DureeJours,
    DateOnly? DateDebut,
    DateOnly? DateFin,
    StatutSouscriptionAgence Statut = StatutSouscriptionAgence.Actif,
    int? FormuleId = null)
{
    public bool EstActive => Statut == StatutSouscriptionAgence.Actif;
}

/// <summary>Formule d'abonnement lue dans la table <c>abonnement</c> ; prix en euros, <c>null</c> s'il n'est pas renseigné.</summary>
public sealed record FormuleAbonnement(int Id, string Nom, int? DureeJours, decimal? Prix = null);

/// <summary>Formule disponible, avec sa limite d'annonces (<c>null</c> si illimitée), son prix, ses services et son état courant.</summary>
public sealed record FormuleAbonnementDisponible(
    int Id,
    string Nom,
    int? DureeJours,
    int? LimiteAnnonces,
    bool EstActuelle,
    decimal? Prix = null,
    FonctionnalitesAbonnement? Fonctionnalites = null)
{
    public FonctionnalitesAbonnement FonctionnalitesEffectives =>
        Fonctionnalites ?? new FonctionnalitesAbonnement(LimiteAnnonces is null, RegleAbonnementAgence.PeutModifierLesImagesParIa(Nom), true);
}

/// <summary>Résultat atomique d'une demande de résiliation de la souscription active.</summary>
public enum ResultatResiliationSouscription
{
    Resiliee,
    DejaResiliee,
    AucuneSouscriptionActive,
}

/// <summary>Utilisation de l'agence, comptée par la base : annonces publiées actives et agents rattachés.</summary>
public sealed record CapacitesAgence(int AnnoncesPubliees, int Agents);

/// <summary>Règles uniques d'abonnement (formule Premium, quota gratuit et accès aux fonctionnalités).</summary>
public static class RegleAbonnementAgence
{
    /// <summary>Libellé du statut d'une souscription en cours (table <c>statut2</c>).</summary>
    public const string StatutActif = "Actif";

    /// <summary>Libellé du statut d'une souscription résiliée (table <c>statut2</c>).</summary>
    public const string StatutAnnule = "Annulé";

    /// <summary>Libellé d'une annonce archivée, exclue du quota gratuit (table <c>etat_vente</c>).</summary>
    public const string EtatVenteArchive = "Archivé";

    /// <summary>Limite par défaut sans abonnement actif (agence entière ou propriétaire particulier).</summary>
    public const int LimiteGratuiteParDefaut = 2;

    /// <summary>Plafond d'annonces en Premium (<c>null</c> = annonces illimitées).</summary>
    public static readonly int? PlafondPremiumParDefaut = null;

    public const string NomFormulePlus = "Plus";
    public const decimal PrixFormulePlus = 9.99m;
    public const int LimitePlus = 10;
    public const string NomFormulePremium = "Premium";

    /// <summary>Ancien libellé de démonstration conservé valide pour les souscriptions existantes.</summary>
    public const string NomFormulePremiumDemoLegacy = "Premium (démo)";

    public const decimal PrixFormulePremium = 19.99m;

    /// <summary>Durée nominale d'un mois stockée dans la table <c>abonnement</c>.</summary>
    public const int DureeJoursFormulePremium = 30;

    /// <summary>Indique si une formule active correspond à l'offre Premium (y compris l'ancienne formule de démo).</summary>
    public static bool EstFormulePremium(string? nomFormule) =>
        !string.IsNullOrWhiteSpace(nomFormule)
        && (string.Equals(nomFormule.Trim(), NomFormulePremium, StringComparison.OrdinalIgnoreCase)
            || string.Equals(nomFormule.Trim(), NomFormulePremiumDemoLegacy, StringComparison.OrdinalIgnoreCase));

    /// <summary>Indique si une formule de la table <c>abonnement</c> est proposée à la nouvelle souscription.</summary>
    public static bool EstFormuleProposee(string? nomFormule) =>
        EstFormulePlus(nomFormule)
        || string.Equals(nomFormule?.Trim(), NomFormulePremium, StringComparison.OrdinalIgnoreCase);

    private static bool EstFormulePlus(string? nom) =>
        string.Equals(nom?.Trim(), NomFormulePlus, StringComparison.OrdinalIgnoreCase);

    /// <summary>Règle unique d'accès à la modification d'images par IA : réservée à un abonnement Premium actif.</summary>
    public static bool PeutModifierLesImagesParIa(string? nomFormuleActive) =>
        EstFormulePremium(nomFormuleActive);

    /// <summary>Fonctionnalités accessibles selon la formule active ; les visites 360° sont gratuites pour tous.</summary>
    public static FonctionnalitesAbonnement Fonctionnalites(ConfigurationAnnonces configuration, string? nomFormuleActive) =>
        new(
            AnnoncesIllimitees: LimiteAnnonces(configuration, nomFormuleActive) is null,
            RetouchePhotoIa: PeutModifierLesImagesParIa(nomFormuleActive),
            Visites360: true);

    /// <summary>
    /// Limite d'annonces d'une agence : celle d'une règle spécifique en configuration, sinon illimitée (<c>null</c>)
    /// pour Premium, 10 pour Plus, sinon la limite gratuite par défaut (2).
    /// </summary>
    public static int? LimiteAnnonces(ConfigurationAnnonces configuration, string? nomFormule) =>
        LimiteAnnoncesCompte(configuration, estMembreAgence: true, nomFormule);

    /// <summary>
    /// Limite d'annonces publiées actives d'un compte (agence ou propriétaire particulier) :
    /// <c>null</c> signifie illimité (formule Premium active sans plafond configuré).
    /// </summary>
    public static int? LimiteAnnoncesCompte(
        ConfigurationAnnonces configuration,
        bool estMembreAgence,
        string? nomFormule)
    {
        if (nomFormule is not null
            && configuration.LimitesParAbonnement.TryGetValue(nomFormule, out int limiteFormule))
        {
            return Math.Max(1, limiteFormule);
        }

        if (EstFormulePlus(nomFormule))
            return LimitePlus;

        if (EstFormulePremium(nomFormule))
        {
            return configuration.PlafondAnnoncesPremium is int plafond
                ? Math.Max(1, plafond)
                : null;
        }

        int limiteGratuite = estMembreAgence
            ? configuration.LimiteAgenceParDefaut
            : configuration.LimiteParticulier;
        return Math.Max(1, limiteGratuite);
    }

    /// <summary>
    /// Calcule la date de fin après une période : un mois calendaire pour la formule mensuelle (30 jours),
    /// sinon le nombre de jours configuré.
    /// </summary>
    public static DateOnly AjouterPeriode(DateOnly dateDebut, int dureeJours) =>
        dureeJours == DureeJoursFormulePremium
            ? dateDebut.AddMonths(1)
            : dateDebut.AddDays(dureeJours);
}
