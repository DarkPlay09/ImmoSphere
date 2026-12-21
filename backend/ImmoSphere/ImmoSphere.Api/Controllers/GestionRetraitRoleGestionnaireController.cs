using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Retrait du rôle de gestionnaire d'un autre gestionnaire de l'agence (N4 / D1).
/// L'agent redevient simple agent immobilier, reste dans l'équipe et conserve ses annonces.
/// </summary>
[Route("api/gestion/agence/equipe")]
public class GestionRetraitRoleGestionnaireController : GestionAgenceControllerBase
{
    private readonly IRetraitRoleGestionnaireService _service;
    private readonly ILogger<GestionRetraitRoleGestionnaireController> _logger;

    public GestionRetraitRoleGestionnaireController(
        IRetraitRoleGestionnaireService service,
        ILogger<GestionRetraitRoleGestionnaireController> logger)
        : base(logger)
    {
        _service = service;
        _logger = logger;
    }

    /// <summary>403 pour non-gestionnaire ou autre agence ; 409 si soi-même, non gestionnaire ou dernier gestionnaire.</summary>
    [HttpDelete("{agentId:int}/gestionnaire")]
    [ProducesResponseType<MembreEquipeResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> DemoteManager(int agentId, CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            try
            {
                var resultat = await _service.RetirerRoleAsync(identityUserId, agentId, cancellationToken);
                _logger.LogInformation(
                    "Rôle gestionnaire retiré : gestionnaire={ManagerIdentityId}, cible={TargetAgentId}, agence={AgenceId}, dateUtc={DateUtc}",
                    identityUserId,
                    agentId,
                    resultat.AgenceId,
                    DateTimeOffset.UtcNow);
                return Ok(EquipeAgenceDtoMapper.ToDto(resultat.Membre));
            }
            catch (AgentAutreAgenceInterditException ex)
            {
                _logger.LogWarning(
                    "Retrait rôle gestionnaire refusé (autre agence) : gestionnaire={ManagerIdentityId}, cible={TargetAgentId}",
                    identityUserId,
                    agentId);
                return StatusCode(StatusCodes.Status403Forbidden, new ApiError(ApiErrorCodes.AgentNotInAgency, ex.Message));
            }
            catch (AgentNotFoundException ex)
            {
                return NotFound(new ApiError(ApiErrorCodes.AgentNotFound, ex.Message));
            }
            catch (ConflitEquipeAgenceException ex)
            {
                string code = ex.Conflit switch
                {
                    ConflitEquipeAgence.DernierGestionnaire => ApiErrorCodes.AgenceLastManager,
                    ConflitEquipeAgence.RetraitDeSoiMeme => ApiErrorCodes.CannotRemoveSelf,
                    ConflitEquipeAgence.NonGestionnaire => ApiErrorCodes.AgentNotManager,
                    _ => ApiErrorCodes.AgenceLastManager,
                };
                _logger.LogInformation(
                    "Retrait rôle gestionnaire refusé ({Code}) : gestionnaire={ManagerIdentityId}, cible={TargetAgentId}",
                    code,
                    identityUserId,
                    agentId);
                return Conflict(new ApiError(code, ex.Message));
            }
        });
}
