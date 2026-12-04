using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Abonnement de l'agence de l'agent gestionnaire connecté (UC26, US 26.7), en consultation seule.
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
}
