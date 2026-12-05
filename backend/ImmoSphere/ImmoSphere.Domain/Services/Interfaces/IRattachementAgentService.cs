using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Ajout d'un professionnel existant à l'équipe et retrait d'un agent (UC27).</summary>
public interface IRattachementAgentService
{
    /// <summary>Professionnel dont l'adresse e-mail est exactement celle saisie, avec sa situation.</summary>
    Task<CandidatEquipeAgence> RechercherCandidatAsync(
        string identityUserId,
        string? email,
        CancellationToken cancellationToken);

    /// <summary>Rattache le professionnel à l'agence du gestionnaire et le renvoie tel qu'il apparaît dans l'équipe.</summary>
    Task<MembreEquipeAgence> AjouterAsync(string identityUserId, string? email, CancellationToken cancellationToken);

    Task RetirerAsync(string identityUserId, int agentId, CancellationToken cancellationToken);
}
