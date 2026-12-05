using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Repository;

/// <summary>Rattachement d'un professionnel à une agence et retrait d'un agent (UC27).</summary>
public interface IRattachementAgentRepository
{
    /// <summary>
    /// Compte qui a le rôle « Agent immobilier » et cette adresse e-mail exacte (comparée sans casse) ;
    /// <c>null</c> pour un compte inexistant ou non professionnel.
    /// </summary>
    Task<ProfessionnelTrouve?> FindProfessionnelAsync(string email, CancellationToken cancellationToken);

    /// <summary>
    /// Rattache le professionnel à l'agence s'il n'a toujours aucune agence (mise à jour conditionnelle) ;
    /// <c>false</c> si un autre rattachement l'a précédé.
    /// </summary>
    Task<bool> RattacherAsync(int agentId, int agenceId, CancellationToken cancellationToken);

    /// <summary>Agent de cette agence ; <c>null</c> s'il n'en fait pas partie.</summary>
    Task<AgentARetirer?> FindAgentAsync(int agenceId, int agentId, CancellationToken cancellationToken);

    Task<int> CountGestionnairesAsync(int agenceId, CancellationToken cancellationToken);

    /// <summary>Vrai si l'agent est l'annonceur d'un brouillon ou d'une annonce publiée.</summary>
    Task<bool> HasAnnoncesEnCoursAsync(int agentId, CancellationToken cancellationToken);

    /// <summary>
    /// Vide l'agence de l'agent et lui retire le rôle « Agent gestionnaire », lié à l'agence ;
    /// son compte et son rôle « Agent immobilier » restent. <c>false</c> s'il n'était plus dans l'agence.
    /// </summary>
    Task<bool> DetacherAsync(int agentId, int agenceId, CancellationToken cancellationToken);

    /// <summary>
    /// Symétrique du retrait (US 27.3) : donne le rôle « Agent gestionnaire » à l'agent s'il est toujours dans l'agence.
    /// <c>false</c> s'il n'y est plus ou s'il est déjà gestionnaire (une promotion concurrente l'a précédé).
    /// </summary>
    Task<bool> PromouvoirGestionnaireAsync(int agentId, int agenceId, CancellationToken cancellationToken);
}
