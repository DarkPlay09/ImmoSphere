namespace ImmoSphere.Domain.Core.Admin;

/// <summary>Statut d'un compte administrateur affiché dans la liste (UC35).</summary>
public enum StatutAdministrateur
{
    Actif,
    EnAttente,
}

/// <summary>Raison pour laquelle un utilisateur trouvé ne peut pas recevoir les droits administrateur.</summary>
public enum RaisonIneligibiliteAdmin
{
    DejaAdministrateur,
    RoleProfessionnelExistant,
}

/// <summary>Résultat atomique de l'attribution du rôle administrateur (UC35, règles 5 et 6).</summary>
public enum ResultatAttributionAdmin
{
    Attribue,
    UtilisateurIntrouvable,
    DejaAdministrateur,
    RoleProfessionnelExistant,
}

/// <summary>Résultat atomique du retrait du rôle administrateur (UC35, règles 5 et 6).</summary>
public enum ResultatRetraitAdmin
{
    Retire,
    UtilisateurIntrouvable,
    NonAdministrateur,
    DernierAdministrateur,
}

/// <summary>Identité minimale de l'administrateur connecté, renvoyée par le contrôle d'accès.</summary>
public sealed record AccesAdministrateur(
    int Id,
    string IdentityUserId,
    string Prenom,
    string Nom,
    string Email);

/// <summary>Un administrateur de la plateforme tel qu'affiché dans la gestion des administrateurs (UC35).</summary>
public sealed record AdministrateurCompte(
    int Id,
    string IdentityUserId,
    string Prenom,
    string Nom,
    string Email,
    DateTimeOffset? DateAttribution,
    StatutAdministrateur Statut);

/// <summary>Utilisateur trouvé lors de la recherche d'un futur administrateur (UC35).</summary>
public sealed record CandidatAdministrateur(
    int Id,
    string Prenom,
    string Nom,
    string Email,
    string? RolePrincipal,
    bool EstDejaAdministrateur,
    bool EstEligible,
    RaisonIneligibiliteAdmin? RaisonIneligibilite);

/// <summary>Paramètres validés de liste paginée des administrateurs.</summary>
public sealed record RechercheAdministrateurs(string? Texte, int Page, int TaillePage);

/// <summary>Page d'administrateurs retournée par le dépôt.</summary>
public sealed record PageAdministrateurs(
    IReadOnlyList<AdministrateurCompte> Elements,
    int Total,
    int Page,
    int TaillePage,
    int TotalPages);
