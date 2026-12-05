using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Demandes de visite et rendez-vous de l'agence de l'agent gestionnaire connecté (UC26, US 26.4 et 26.5).
/// L'agence vient toujours du jeton, jamais de l'URL ni des paramètres.
/// </summary>
[Route("api/gestion/agence/rendez-vous")]
public class GestionRendezVousAgenceController : GestionAgenceControllerBase
{
    private readonly IRendezVousAgenceService _service;

    public GestionRendezVousAgenceController(
        IRendezVousAgenceService service,
        ILogger<GestionRendezVousAgenceController> logger)
        : base(logger)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType<RendezVousAgenceResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetRendezVous(
        [FromQuery] RendezVousAgenceQueryDto query,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            var filtres = new FiltresRendezVousAgence(
                query.Q, query.Agent, query.Bien, query.Statut, query.Periode, query.Page, query.PageSize);
            var page = await _service.ListRendezVousAsync(identityUserId, filtres, cancellationToken);
            return Ok(RendezVousAgenceDtoMapper.ToDto(page));
        });
}
