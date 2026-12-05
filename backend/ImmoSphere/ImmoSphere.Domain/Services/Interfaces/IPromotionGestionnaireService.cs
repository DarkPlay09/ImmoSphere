using ImmoSphere.Domain.Core.Agence;

namespace ImmoSphere.Domain.Services.Interfaces;

/// <summary>Définition d'un agent de l'équipe comme agent gestionnaire (UC27, US 27.3).</summary>
public interface IPromotionGestionnaireService
{
    /// <summary>
    /// Donne les droits de gestion de l'agence du gestionnaire connecté à l'un de ses agents
    /// et renvoie l'agent tel qu'il apparaît désormais dans l'équipe.
    /// </summary>
    Task<MembreEquipeAgence> PromouvoirAsync(string identityUserId, int agentId, CancellationToken cancellationToken);
}
