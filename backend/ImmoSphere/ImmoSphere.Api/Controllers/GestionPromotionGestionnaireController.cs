using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Définition d'un agent de l'équipe comme agent gestionnaire (UC27, US 27.3).
/// L'agence vient toujours du jeton ; seul l'identifiant de l'agent vient de l'URL.
/// </summary>
[Route("api/gestion/agence/equipe")]
public class GestionPromotionGestionnaireController : GestionAgenceControllerBase
{
    private readonly IPromotionGestionnaireService _service;
    private readonly ILogger<GestionPromotionGestionnaireController> _logger;

    public GestionPromotionGestionnaireController(
        IPromotionGestionnaireService service,
        ILogger<GestionPromotionGestionnaireController> logger)
        : base(logger)
    {
        _service = service;
        _logger = logger;
    }

    /// <summary>Un agent d'une autre agence ou inexistant donne 404 ; un agent déjà gestionnaire, 409.</summary>
    [HttpPost("{agentId:int}/gestionnaire")]
    [ProducesResponseType<MembreEquipeResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> PromoteToManager(int agentId, CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            try
            {
                var membre = await _service.PromouvoirAsync(identityUserId, agentId, cancellationToken);
                _logger.LogInformation("Agent {AgentId} défini comme gestionnaire", agentId);
                return Ok(EquipeAgenceDtoMapper.ToDto(membre));
            }
            catch (AgentNotFoundException ex)
            {
                return NotFound(new ApiError(ApiErrorCodes.AgentNotFound, ex.Message));
            }
            catch (ConflitEquipeAgenceException ex) when (ex.Conflit == ConflitEquipeAgence.DejaGestionnaire)
            {
                _logger.LogInformation("Promotion refusée : agent {AgentId} déjà gestionnaire", agentId);
                return Conflict(new ApiError(ApiErrorCodes.AgentAlreadyManager, ex.Message));
            }
        });
}
