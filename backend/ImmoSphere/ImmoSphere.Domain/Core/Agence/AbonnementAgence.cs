using ImmoSphere.Domain.Core.Bien;

namespace ImmoSphere.Domain.Core.Agence;

/// <summary>
/// Abonnement de l'agence vu par son gestionnaire (UC26, US 26.7), en consultation seule.
/// <see cref="Souscription"/> vaut <c>null</c> si aucun membre de l'agence n'a de souscription active.
/// </summary>
public sealed record AbonnementAgence(
    SouscriptionAgence? Souscription,
    int LimiteAnnonces,
    CapacitesAgence Capacites);

/// <summary>
/// Souscription active (table <c>souscription</c>) d'un membre de l'agence à une formule (table <c>abonnement</c>) :
/// nom et durée en jours de la formule, dates de la période en cours.
/// </summary>
public sealed record SouscriptionAgence(
    string NomFormule,
    int? DureeJours,
    DateOnly? DateDebut,
    DateOnly? DateFin);

/// <summary>Utilisation de l'agence, comptée par la base : annonces publiées et agents rattachés.</summary>
public sealed record CapacitesAgence(int AnnoncesPubliees, int Agents);

/// <summary>Règles de l'abonnement d'une agence partagées avec le quota de création d'annonces.</summary>
public static class RegleAbonnementAgence
{
    /// <summary>Libellé du statut d'une souscription en cours (table <c>statut_souscription</c>).</summary>
    public const string StatutActif = "Actif";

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
