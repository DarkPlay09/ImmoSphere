namespace ImmoSphere.Domain.Core.Agence;

/// <summary>
/// Chiffres des quatre cartes du tableau de bord (UC26, US 26.9), sur toute l'agence :
/// annonces publiées, brouillons, demandes de visite à confirmer et modifications de rendez-vous à traiter.
/// </summary>
public sealed record CompteursTableauDeBordAgence(
    int AnnoncesActives,
    int Brouillons,
    int VisitesAConfirmer,
    int ModificationsEnAttente);

/// <summary>Vue d'ensemble de l'agence affichée à l'entrée de l'espace de gestion.</summary>
public sealed record TableauDeBordAgence(
    CompteursTableauDeBordAgence Compteurs,
    IReadOnlyList<RendezVousAgence> DemandesATraiter,
    IReadOnlyList<AnnonceAgence> DernieresAnnonces);

/// <summary>Tailles des listes du tableau de bord (maquette 336:2).</summary>
public static class ReferentielTableauDeBordAgence
{
    /// <summary>Demandes de visite en attente les plus proches dans le temps.</summary>
    public const int NombreDemandesATraiter = 2;

    /// <summary>Annonces les plus récemment créées.</summary>
    public const int NombreDernieresAnnonces = 4;
}
