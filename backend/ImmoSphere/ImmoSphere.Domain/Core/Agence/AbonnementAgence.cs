using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Domain.Core.Agence;

/// <summary>Statut d'une souscription exposée dans l'espace de gestion de l'agence.</summary>
public enum StatutSouscriptionAgence
{
    Actif,
    Resilie,
}

/// <summary>
/// Abonnement de l'agence vu par son gestionnaire (UC26, US 26.7 + UC24).
/// <see cref="Souscription"/> vaut <c>null</c> si aucun membre de l'agence n'a de souscription en cours (active ou résiliée).
/// </summary>
public sealed record AbonnementAgence(
    SouscriptionAgence? Souscription,
    int LimiteAnnonces,
    CapacitesAgence Capacites);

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

/// <summary>Formule disponible pour une agence, avec sa limite d'annonces, son prix et son état courant.</summary>
public sealed record FormuleAbonnementDisponible(
    int Id,
    string Nom,
    int? DureeJours,
    int LimiteAnnonces,
    bool EstActuelle,
    decimal? Prix = null);

/// <summary>Résultat atomique d'une demande de résiliation de la souscription active.</summary>
public enum ResultatResiliationSouscription
{
    Resiliee,
    DejaResiliee,
    AucuneSouscriptionActive,
}

/// <summary>Utilisation de l'agence, comptée par la base : annonces publiées et agents rattachés.</summary>
public sealed record CapacitesAgence(int AnnoncesPubliees, int Agents);

/// <summary>Règles de l'abonnement d'une agence partagées avec le quota de création d'annonces.</summary>
public static class RegleAbonnementAgence
{
    /// <summary>Libellé du statut d'une souscription en cours (table <c>statut2</c>).</summary>
    public const string StatutActif = "Actif";

    /// <summary>Libellé du statut d'une souscription résiliée (table <c>statut2</c>).</summary>
    public const string StatutAnnule = "Annulé";

    /// <summary>
    /// Limite d'annonces d'une agence : celle de la formule dans la configuration (<c>Annonces:LimitesParAbonnement</c>),
    /// sinon la limite par défaut des agences ; jamais moins d'une annonce. Même règle que le quota de création.
    /// </summary>
    public static int LimiteAnnonces(ConfigurationAnnonces configuration, string? nomFormule)
    {
        int limite = nomFormule is not null
                     && configuration.LimitesParAbonnement.TryGetValue(nomFormule, out int limiteFormule)
            ? limiteFormule
            : configuration.LimiteAgenceParDefaut;

        return Math.Max(1, limite);
    }
}
