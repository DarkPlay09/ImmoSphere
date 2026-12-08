using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Tableau de bord de l'agence de l'agent gestionnaire connecté (UC26, US 26.9).
/// L'agence vient toujours du jeton, jamais de l'URL ni des paramètres.
/// </summary>
[Route("api/gestion/agence/tableau-de-bord")]
public class GestionTableauDeBordAgenceController : GestionAgenceControllerBase
{
    private readonly ITableauDeBordAgenceService _service;

    public GestionTableauDeBordAgenceController(
        ITableauDeBordAgenceService service,
        ILogger<GestionTableauDeBordAgenceController> logger)
        : base(logger)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType<TableauDeBordAgenceResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetTableauDeBord(CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            var tableau = await _service.GetTableauDeBordAsync(identityUserId, cancellationToken);
            return Ok(TableauDeBordAgenceDtoMapper.ToDto(tableau));
        });
}
