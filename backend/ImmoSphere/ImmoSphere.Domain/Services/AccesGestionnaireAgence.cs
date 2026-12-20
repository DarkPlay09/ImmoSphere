using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Périmètre d'accès résolu d'un membre de l'espace agence (UC26) :
/// toute l'agence pour le gestionnaire (<see cref="AgentLimiteId"/> nul), uniquement ses biens pour l'agent simple.
/// </summary>
public sealed record AccesAgentAgence(int AgenceId, bool EstGestionnaire, int? AgentLimiteId);

/// <summary>
/// Règle d'accès commune à l'espace de gestion (UC26) : l'agence vient toujours de l'utilisateur connecté.
/// </summary>
public static class AccesGestionnaireAgence
{
    /// <summary>Renvoie l'agence du gestionnaire ; refuse un non-gestionnaire ou un gestionnaire sans agence.</summary>
    public static async Task<int> GetAgenceIdAsync(
        IGestionAgenceRepository repository,
        string identityUserId,
        CancellationToken cancellationToken) =>
        (await GetGestionnaireAsync(repository, identityUserId, cancellationToken)).AgenceId;

    /// <summary>Renvoie l'agence et l'identifiant métier du gestionnaire connecté.</summary>
    public static async Task<(int AgenceId, int? UtilisateurId)> GetGestionnaireAsync(
        IGestionAgenceRepository repository,
        string identityUserId,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identityUserId);

        var gestionnaire = await repository.FindGestionnaireAsync(identityUserId, cancellationToken);
        if (gestionnaire is not { EstGestionnaire: true })
        {
            throw new AgenceManagerRequiredException();
        }

        int agenceId = gestionnaire.AgenceId ?? throw new AgenceNonRattacheeException();
        return (agenceId, gestionnaire.UtilisateurId);
    }

    /// <summary>
    /// Renvoie le périmètre d'accès d'un membre de l'espace agence (gestionnaire ou agent simple).
    /// Refuse les comptes sans rôle d'agent (403) et les agents sans agence (404).
    /// </summary>
    public static async Task<AccesAgentAgence> GetAgentAsync(
        IGestionAgenceRepository repository,
        string identityUserId,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identityUserId);

        var membre = await repository.FindGestionnaireAsync(identityUserId, cancellationToken);
        if (membre is null || (!membre.EstGestionnaire && !membre.EstAgent))
        {
            throw new AgenceManagerRequiredException();
        }

        int agenceId = membre.AgenceId ?? throw new AgenceNonRattacheeException();
        if (!membre.EstGestionnaire && membre.UtilisateurId is null)
        {
            throw new AgenceManagerRequiredException();
        }

        return new AccesAgentAgence(agenceId, membre.EstGestionnaire, membre.EstGestionnaire ? null : membre.UtilisateurId);
    }
}
