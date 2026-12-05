using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Abonnement de l'agence de l'agent gestionnaire connecté (UC26, US 26.7 + UC24) : consultation,
/// catalogue des formules et résiliation de la souscription active.
/// L'agence vient toujours du jeton, jamais de l'URL ni des paramètres.
/// </summary>
[Route("api/gestion/agence/abonnement")]
public class GestionAbonnementAgenceController : GestionAgenceControllerBase
{
    private readonly IAbonnementAgenceService _service;

    public GestionAbonnementAgenceController(
        IAbonnementAgenceService service,
        ILogger<GestionAbonnementAgenceController> logger)
        : base(logger)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType<AbonnementAgenceResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetAbonnement(CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            var abonnement = await _service.GetAbonnementAsync(identityUserId, cancellationToken);
            return Ok(AbonnementAgenceDtoMapper.ToDto(abonnement));
        });

    [HttpGet("formules")]
    [ProducesResponseType<IReadOnlyList<FormuleAbonnementResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetFormules(CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            var formules = await _service.GetFormulesAsync(identityUserId, cancellationToken);
            return Ok(AbonnementAgenceDtoMapper.ToDtos(formules));
        });

    [HttpPost("resiliation")]
    [ProducesResponseType<AbonnementAgenceResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> ResilierAbonnement(CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            try
            {
                var abonnement = await _service.ResilierAbonnementAsync(identityUserId, cancellationToken);
                return Ok(AbonnementAgenceDtoMapper.ToDto(abonnement));
            }
            catch (AbonnementDejaResilieException ex)
            {
                return Conflict(new ApiError(ApiErrorCodes.SubscriptionAlreadyCancelled, ex.Message));
            }
            catch (AucunAbonnementActifException ex)
            {
                return Conflict(new ApiError(ApiErrorCodes.NoActiveSubscription, ex.Message));
            }
        });
}
