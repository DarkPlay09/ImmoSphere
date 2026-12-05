using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Annonces de l'agence de l'agent gestionnaire connecté (UC26, US 26.3) : celles de tous ses agents.
/// L'agence vient toujours du jeton, jamais de l'URL ni des paramètres.
/// </summary>
[Route("api/gestion/agence/annonces")]
public class GestionAnnoncesAgenceController : GestionAgenceControllerBase
{
    private readonly IAnnoncesAgenceService _service;

    public GestionAnnoncesAgenceController(IAnnoncesAgenceService service, ILogger<GestionAnnoncesAgenceController> logger)
        : base(logger)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType<AnnoncesAgenceResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetAnnonces(
        [FromQuery] AnnoncesAgenceQueryDto query,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            var filtres = new FiltresAnnoncesAgence(
                query.Q, query.Agent, query.Statut, query.Transaction, query.Type, query.Tri, query.Page, query.PageSize);
            var page = await _service.ListAnnoncesAsync(identityUserId, filtres, cancellationToken);
            return Ok(AnnoncesAgenceDtoMapper.ToDto(page));
        });
}
