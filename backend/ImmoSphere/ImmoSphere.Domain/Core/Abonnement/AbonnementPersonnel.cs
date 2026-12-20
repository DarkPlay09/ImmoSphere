using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Core.Abonnement;

/// <summary>Profil minimal d'un compte pour résoudre son périmètre d'abonnement (agence ou particulier).</summary>
public sealed record CompteAbonnement(
    int UtilisateurId,
    int? AgenceId,
    bool EstGestionnaireAgence);

/// <summary>
/// État synthétique de l'abonnement pour tout compte connecté (particulier, agent simple ou gestionnaire),
/// utilisé pour exposer les fonctionnalités disponibles (modification d'images par IA, visites 360°, annonces illimitées).
/// </summary>
public sealed record StatutFonctionnalitesCompte(
    bool EstPremium,
    string? NomFormule,
    FonctionnalitesAbonnement Fonctionnalites,
    bool EstMembreAgence,
    bool EstGestionnaireAgence);

/// <summary>Abonnement personnel d'un propriétaire particulier (sans agence).</summary>
public sealed record AbonnementPersonnel(
    SouscriptionAgence? Souscription,
    int? LimiteAnnonces,
    int AnnoncesPubliees,
    FonctionnalitesAbonnement Fonctionnalites,
    int LimiteGratuite = RegleAbonnementAgence.LimiteGratuiteParDefaut);

/// <summary>Souscription personnelle à créer pour un propriétaire particulier.</summary>
public sealed record NouvelleSouscriptionPersonnelle(
    int UtilisateurId,
    int FormuleId,
    DateOnly DateDebut,
    DateOnly DateFin);
