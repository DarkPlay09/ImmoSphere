using ImmoSphere.Api.Dtos.Admin;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Services;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers.Admin;

/// <summary>Gestion des administrateurs de la plateforme (UC35, US 35.1 à 35.3).</summary>
[Route("api/admin/administrateurs")]
public sealed class AdminAdministrateursController : AdminControllerBase
{
    private readonly IAdministrateurService _service;
    private readonly ILogger<AdminAdministrateursController> _logger;

    public AdminAdministrateursController(
        IAdministrateurService service,
        ILogger<AdminAdministrateursController> logger)
        : base(logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType<PageAdministrateursResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    public Task<IActionResult> List(
        [FromQuery] string? recherche = null,
        [FromQuery] int page = 1,
        [FromQuery] int taillePage = AdministrateurService.TaillePageParDefaut,
        CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            var resultat = await _service.ListAsync(identityUserId, recherche, page, taillePage, cancellationToken);
            return Ok(AdminDtoMapper.ToDto(resultat, identityUserId));
        });

    [HttpGet("candidats")]
    [ProducesResponseType<IReadOnlyList<CandidatAdministrateurResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    public Task<IActionResult> SearchCandidats(
        [FromQuery] string? recherche = null,
        [FromQuery] int limite = AdministrateurService.LimiteCandidatsParDefaut,
        CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            var candidats = await _service.SearchCandidatsAsync(identityUserId, recherche, limite, cancellationToken);
            return Ok(candidats.Select(AdminDtoMapper.ToDto).ToList());
        });

    [HttpPost]
    [ProducesResponseType<AdministrateurResponseDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> AttribuerDroits(
        [FromBody] AttribuerAdminRequestDto? request,
        CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            if (request is null || request.UtilisateurId <= 0)
            {
                return BadRequest(new ApiError(ApiErrorCodes.AdminUserNotFound, "Identifiant utilisateur invalide."));
            }

            var admin = await _service.AttribuerDroitsAsync(identityUserId, request.UtilisateurId, cancellationToken);
            _logger.LogInformation("Droits administrateur attribués à l'utilisateur {UtilisateurId}.", admin.Id);
            return StatusCode(StatusCodes.Status201Created, AdminDtoMapper.ToDto(admin, identityUserId));
        });

    [HttpDelete("{utilisateurId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> RetirerDroits(int utilisateurId, CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            await _service.RetirerDroitsAsync(identityUserId, utilisateurId, cancellationToken);
            _logger.LogInformation("Droits administrateur retirés à l'utilisateur {UtilisateurId}.", utilisateurId);
            return NoContent();
        });
}
