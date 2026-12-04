using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Équipe de l'agence de l'agent gestionnaire connecté (UC26, US 26.2).</summary>
public interface IEquipeAgenceService
{
    /// <summary>
    /// Agents de l'agence du gestionnaire, filtrés par texte (nom, prénom, e-mail) et par code de rôle.
    /// </summary>
    Task<IReadOnlyList<MembreEquipeAgence>> ListMembresAsync(
        string identityUserId,
        string? recherche,
        string? codeRole,
        CancellationToken cancellationToken);
}
