using ImmoSphere.Api.Dtos.Avis;
using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Avis clients de l'agence de l'agent gestionnaire connecté (UC26, US 26.6).
/// L'agence vient toujours du jeton, jamais de l'URL ni des paramètres.
/// </summary>
[Route("api/gestion/agence/avis")]
public class GestionAvisAgenceController : GestionAgenceControllerBase
{
    private readonly IAvisGestionAgenceService _service;

    public GestionAvisAgenceController(IAvisGestionAgenceService service, ILogger<GestionAvisAgenceController> logger)
        : base(logger)
    {
        _service = service;
    }

    /// <param name="q">Texte cherché dans le prénom de l'auteur, le commentaire et la localité du bien (sans casse).</param>
    /// <param name="query">Page (1 par défaut) et taille de page (10 par défaut, 50 au plus), comme pour les avis publics.</param>
    [HttpGet]
    [ProducesResponseType<AvisGestionPageResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetAvis(
        [FromQuery] string? q,
        [FromQuery] AvisQuery query,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            if (!AvisQueryParser.TryParse(query, out int page, out int taillePage, out var erreur))
            {
                return BadRequest(erreur);
            }

            try
            {
                var resultat = await _service.GetAvisAsync(identityUserId, q, page, taillePage, cancellationToken);
                return Ok(AvisGestionAgenceDtoMapper.ToDto(resultat));
            }
            catch (PaginationAvisInvalideException ex)
            {
                return BadRequest(new ApiError(AvisQueryParser.CodeErreur(ex.Parametre), ex.Message));
            }
        });
}
