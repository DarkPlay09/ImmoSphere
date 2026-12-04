namespace ImmoSphere.Domain.Core.Agence;

/// <summary>Rôle d'un agent dans son agence (UC26, US 26.2).</summary>
public enum RoleMembreEquipe
{
    AgentGestionnaire,
    AgentImmobilier,
}

/// <summary>État du compte d'un agent : actif, ou e-mail pas encore confirmé.</summary>
public enum StatutMembreEquipe
{
    Actif,
    EnAttente,
}

/// <summary>
/// Agent de l'équipe vu par le gestionnaire de la même agence.
/// Ne contient que des coordonnées professionnelles, jamais d'identifiant de compte Identity.
/// </summary>
public sealed record MembreEquipeAgence(
    int Id,
    string Prenom,
    string Nom,
    string? Photo,
    RoleMembreEquipe Role,
    ContactMembreEquipe Contact,
    int NombreBiens,
    StatutMembreEquipe Statut);

/// <summary>Coordonnées professionnelles d'un agent.</summary>
public sealed record ContactMembreEquipe(string? Email, string? Telephone);

/// <summary>Recherche (nom, prénom ou e-mail, sans casse) et filtre de rôle, appliqués par la base.</summary>
public sealed record RechercheEquipeAgence(string? Texte, RoleMembreEquipe? Role);

/// <summary>Limites et codes stables de la liste de l'équipe.</summary>
public static class ReferentielEquipeAgence
{
    /// <summary>Limite de sécurité : une équipe d'agence est petite, la liste n'est donc pas paginée.</summary>
    public const int NombreMaxMembres = 200;

    public const int LongueurMaxRecherche = 100;

    /// <summary>Codes de rôle échangés avec le front.</summary>
    public static readonly IReadOnlyDictionary<string, RoleMembreEquipe> CodesRole =
        new Dictionary<string, RoleMembreEquipe>
        {
            ["AGENT_GESTIONNAIRE"] = RoleMembreEquipe.AgentGestionnaire,
            ["AGENT_IMMOBILIER"] = RoleMembreEquipe.AgentImmobilier,
        };

    public static string CodeRole(RoleMembreEquipe role) => CodesRole.First(paire => paire.Value == role).Key;
}
