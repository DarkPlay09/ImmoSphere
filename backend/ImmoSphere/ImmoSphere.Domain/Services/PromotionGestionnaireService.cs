using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Définition d'un agent comme gestionnaire (UC27, US 27.3), symétrique du retrait de l'UC27.
/// L'agence vient toujours du gestionnaire connecté : un agent d'une autre agence reçoit le même refus
/// qu'un agent inexistant, pour ne rien révéler.
/// </summary>
public sealed class PromotionGestionnaireService : IPromotionGestionnaireService
{
    private readonly IGestionAgenceRepository _gestionRepository;
    private readonly IRattachementAgentRepository _rattachementRepository;
    private readonly IEquipeAgenceRepository _equipeRepository;
    private readonly INotificationEquipeAgence _notification;

    public PromotionGestionnaireService(
        IGestionAgenceRepository gestionRepository,
        IRattachementAgentRepository rattachementRepository,
        IEquipeAgenceRepository equipeRepository,
        INotificationEquipeAgence notification)
    {
        _gestionRepository = gestionRepository;
        _rattachementRepository = rattachementRepository;
        _equipeRepository = equipeRepository;
        _notification = notification;
    }

    public async Task<MembreEquipeAgence> PromouvoirAsync(
        string identityUserId,
        int agentId,
        CancellationToken cancellationToken)
    {
        int agenceId = await AccesGestionnaireAgence.GetAgenceIdAsync(_gestionRepository, identityUserId, cancellationToken);
        var agent = await TrouverAgentAsync(agenceId, agentId, cancellationToken);
        ExigerNonGestionnaire(agent);

        if (!await _rattachementRepository.PromouvoirGestionnaireAsync(agent.Id, agenceId, cancellationToken))
        {
            // Retrait ou promotion concurrents entre la lecture et l'écriture : on relit pour le bon code.
            ExigerNonGestionnaire(await TrouverAgentAsync(agenceId, agentId, cancellationToken));
            throw new AgentNotFoundException();
        }

        var membre = await _equipeRepository.FindMembreAsync(agenceId, agent.Id, cancellationToken)
            ?? throw new AgentNotFoundException();
        if (agent.Email is { } adresse)
        {
            string nomAgence = (await _gestionRepository.GetProfilAsync(agenceId, cancellationToken))?.Nom ?? string.Empty;
            await _notification.NotifierPromotionGestionnaireAsync(adresse, agent.Prenom, nomAgence);
        }

        return membre;
    }

    private async Task<AgentARetirer> TrouverAgentAsync(int agenceId, int agentId, CancellationToken cancellationToken) =>
        await _rattachementRepository.FindAgentAsync(agenceId, agentId, cancellationToken)
        ?? throw new AgentNotFoundException();

    private static void ExigerNonGestionnaire(AgentARetirer agent)
    {
        if (agent.EstGestionnaire)
        {
            throw new ConflitEquipeAgenceException(
                ConflitEquipeAgence.DejaGestionnaire, "L'agent est déjà gestionnaire de l'agence.");
        }
    }
}
