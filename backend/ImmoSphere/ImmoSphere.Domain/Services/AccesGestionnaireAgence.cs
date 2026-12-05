using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Règle d'accès commune à l'espace de gestion (UC26) : l'agence vient toujours de l'utilisateur connecté.
/// </summary>
public static class AccesGestionnaireAgence
{
    /// <summary>Renvoie l'agence du gestionnaire ; refuse un non-gestionnaire ou un gestionnaire sans agence.</summary>
    public static async Task<int> GetAgenceIdAsync(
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

        return gestionnaire.AgenceId ?? throw new AgenceNonRattacheeException();
    }
}
