using ImmoSphere.Api.Dtos.Admin;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers.Admin;

/// <summary>Gestion et modération des utilisateurs (UC 32, US 32.1 à 32.5).</summary>
[Route("api/admin/utilisateurs")]
public sealed class AdminUtilisateursController : AdminControllerBase
{
    private readonly IModerationUtilisateursService _service;
    private readonly ILogger<AdminUtilisateursController> _logger;

    public AdminUtilisateursController(
        IModerationUtilisateursService service,
        ILogger<AdminUtilisateursController> logger)
        : base(logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType<PageUtilisateursAdminResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    public Task<IActionResult> List(
        [FromQuery] string? recherche = null,
        [FromQuery] string? statut = "tous",
        [FromQuery] string? signalements = "tous",
        [FromQuery] string? typeCompte = "tous",
        [FromQuery] string? tri = "recents",
        [FromQuery] int page = 1,
        [FromQuery] int taillePage = ReglesModerationAdmin.TaillePageParDefaut,
        CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            var result = await _service.ListAsync(
                identityUserId, recherche, statut, signalements, typeCompte, tri, page, taillePage, cancellationToken);
            return Ok(ModerationAdminDtoMapper.ToDto(result));
        });

    [HttpGet("{utilisateurId:int}")]
    [ProducesResponseType<UtilisateurAdminDetailResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetDetail(int utilisateurId, CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            var detail = await _service.GetDetailAsync(identityUserId, utilisateurId, cancellationToken);
            return Ok(ModerationAdminDtoMapper.ToDto(detail));
        });

    [HttpPost("{utilisateurId:int}/avertissements")]
    [ProducesResponseType<AvertissementUtilisateurDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Avertir(
        int utilisateurId,
        [FromBody] AvertirUtilisateurRequestDto? request,
        CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            var avertissement = await _service.AvertirAsync(
                identityUserId, utilisateurId, request?.Message, cancellationToken);
            _logger.LogInformation("Avertissement envoyé à l'utilisateur {UtilisateurId}.", utilisateurId);
            return StatusCode(StatusCodes.Status201Created, ModerationAdminDtoMapper.ToDto(avertissement));
        });

    [HttpPost("{utilisateurId:int}/suspension")]
    [ProducesResponseType<SuspensionActiveDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiModerationConflictError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Suspendre(
        int utilisateurId,
        [FromBody] SuspendreUtilisateurRequestDto? request,
        CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            var suspension = await _service.SuspendreAsync(
                identityUserId, utilisateurId, request?.Type, request?.DureeJours, request?.Motif, cancellationToken);
            _logger.LogInformation("Suspension appliquée à l'utilisateur {UtilisateurId}.", utilisateurId);
            return Ok(ModerationAdminDtoMapper.ToDto(suspension));
        });

    [HttpPost("{utilisateurId:int}/reactivation")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Reactiver(int utilisateurId, CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            await _service.ReactiverAsync(identityUserId, utilisateurId, cancellationToken);
            _logger.LogInformation("Compte réactivé pour l'utilisateur {UtilisateurId}.", utilisateurId);
            return NoContent();
        });
}
