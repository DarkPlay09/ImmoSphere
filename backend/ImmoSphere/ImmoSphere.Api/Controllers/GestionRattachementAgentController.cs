using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Ajout d'un professionnel existant à l'équipe et retrait d'un agent (UC27).
/// L'agence vient toujours du jeton ; seuls l'e-mail cherché et l'identifiant de l'agent viennent du client.
/// </summary>
[Route("api/gestion/agence/equipe")]
public class GestionRattachementAgentController : GestionAgenceControllerBase
{
    private readonly IRattachementAgentService _service;
    private readonly ILogger<GestionRattachementAgentController> _logger;

    public GestionRattachementAgentController(
        IRattachementAgentService service,
        ILogger<GestionRattachementAgentController> logger)
        : base(logger)
    {
        _service = service;
        _logger = logger;
    }

    /// <param name="email">Adresse e-mail exacte du professionnel (sans casse) : aucune recherche partielle.</param>
    [HttpGet("candidat")]
    [ProducesResponseType<CandidatEquipeResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetCandidat([FromQuery] string? email, CancellationToken cancellationToken) =>
        ExecuteEquipeAsync(async identityUserId =>
        {
            var candidat = await _service.RechercherCandidatAsync(identityUserId, email, cancellationToken);
            return Ok(RattachementAgentDtoMapper.ToDto(candidat));
        });

    [HttpPost]
    [ProducesResponseType<MembreEquipeResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> AddAgent([FromBody] AjoutAgentRequestDto? request, CancellationToken cancellationToken) =>
        ExecuteEquipeAsync(async identityUserId =>
        {
            var membre = await _service.AjouterAsync(identityUserId, request?.Email, cancellationToken);
            _logger.LogInformation("Agent {AgentId} ajouté à l'équipe", membre.Id);
            return Ok(EquipeAgenceDtoMapper.ToDto(membre));
        });

    [HttpDelete("{agentId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> RemoveAgent(int agentId, CancellationToken cancellationToken) =>
        ExecuteEquipeAsync(async identityUserId =>
        {
            await _service.RetirerAsync(identityUserId, agentId, cancellationToken);
            _logger.LogInformation("Agent {AgentId} retiré de l'équipe", agentId);
            return NoContent();
        });

    /// <summary>Accès commun de l'espace de gestion, puis refus propres à l'équipe (400, 404 et 409).</summary>
    private Task<IActionResult> ExecuteEquipeAsync(Func<string, Task<IActionResult>> action) =>
        ExecuteAsync(async identityUserId =>
        {
            try
            {
                return await action(identityUserId);
            }
            catch (AgentEmailInvalideException ex)
            {
                return BadRequest(new ApiError(ApiErrorCodes.AgentEmailInvalid, ex.Message));
            }
            catch (AgentNotFoundException ex)
            {
                return NotFound(new ApiError(ApiErrorCodes.AgentNotFound, ex.Message));
            }
            catch (ConflitEquipeAgenceException ex)
            {
                _logger.LogInformation("Modification de l'équipe refusée : {Conflit}", ex.Conflit);
                return Conflict(new ApiError(CodeConflit(ex.Conflit), ex.Message));
            }
        });

    private static string CodeConflit(ConflitEquipeAgence conflit) => conflit switch
    {
        ConflitEquipeAgence.DejaDansVotreAgence => ApiErrorCodes.AgentAlreadyInYourAgency,
        ConflitEquipeAgence.DansUneAutreAgence => ApiErrorCodes.AgentAlreadyInAnotherAgency,
        ConflitEquipeAgence.DernierGestionnaire => ApiErrorCodes.LastManagerCannotBeRemoved,
        ConflitEquipeAgence.RetraitDeSoiMeme => ApiErrorCodes.CannotRemoveSelf,
        _ => ApiErrorCodes.AgentHasListings,
    };
}
