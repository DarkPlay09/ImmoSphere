namespace ImmoSphere.Domain.Core.Agence;

/// <summary>Situation d'un professionnel par rapport à l'agence du gestionnaire (UC27).</summary>
public enum EtatRattachementProfessionnel
{
    AucuneAgence,
    DejaDansVotreAgence,

    /// <summary>Rattaché à une autre agence, jamais nommée au gestionnaire.</summary>
    AutreAgence,
}

/// <summary>
/// Compte professionnel (rôle « Agent immobilier ») trouvé par son adresse e-mail exacte.
/// <see cref="AgenceId"/> sert seulement à calculer l'état : il n'est jamais renvoyé au client.
/// </summary>
public sealed record ProfessionnelTrouve(
    int Id,
    string Prenom,
    string Nom,
    string Email,
    RoleMembreEquipe Role,
    int? AgenceId);

/// <summary>Professionnel proposé au gestionnaire dans la fenêtre « Ajouter un agent ».</summary>
public sealed record CandidatEquipeAgence(
    int Id,
    string Prenom,
    string Nom,
    string Email,
    RoleMembreEquipe Role,
    EtatRattachementProfessionnel Etat);

/// <summary>
/// Agent de l'agence avant son retrait ou sa promotion : son rôle et son compte servent aux règles
/// (dernier gestionnaire, soi-même, déjà gestionnaire).
/// Ne sort jamais du domaine.
/// </summary>
public sealed record AgentARetirer(
    int Id,
    string Prenom,
    string? Email,
    bool EstGestionnaire,
    string IdentityUserId);

/// <summary>Limites du rattachement d'un agent.</summary>
public static class ReferentielRattachementAgent
{
    /// <summary>Longueur maximale d'une adresse e-mail (RFC 5321).</summary>
    public const int LongueurMaxEmail = 254;
}
