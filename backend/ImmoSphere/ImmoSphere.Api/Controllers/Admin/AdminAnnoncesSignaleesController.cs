using ImmoSphere.Api.Dtos.Admin;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers.Admin;

/// <summary>Modération des annonces immobilières signalées (UC 33, US 33.1 à 33.3).</summary>
[Route("api/admin/annonces-signalees")]
public sealed class AdminAnnoncesSignaleesController : AdminControllerBase
{
    private readonly IModerationAnnoncesService _service;
    private readonly ILogger<AdminAnnoncesSignaleesController> _logger;

    public AdminAnnoncesSignaleesController(
        IModerationAnnoncesService service,
        ILogger<AdminAnnoncesSignaleesController> logger)
        : base(logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType<PageAnnoncesSignaleesResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    public Task<IActionResult> List(
        [FromQuery] string? recherche = null,
        [FromQuery] string? statut = "a_examiner",
        [FromQuery] int page = 1,
        [FromQuery] int taillePage = ReglesModerationAdmin.TaillePageParDefaut,
        CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            var pageResult = await _service.ListAsync(
                identityUserId, recherche, statut, page, taillePage, cancellationToken);
            return Ok(ModerationAdminDtoMapper.ToDto(pageResult));
        });

    [HttpGet("{bienId:int}")]
    [ProducesResponseType<AnnonceSignaleeDetailResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetDetail(int bienId, CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            var detail = await _service.GetDetailAsync(identityUserId, bienId, cancellationToken);
            return Ok(ModerationAdminDtoMapper.ToDto(detail));
        });

    [HttpPost("{bienId:int}/retirer")]
    [ProducesResponseType<DecisionModerationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiModerationConflictError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Retirer(
        int bienId,
        [FromBody] MotifModerationRequestDto? request,
        CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            var decision = await _service.RetirerAnnonceAsync(
                identityUserId, bienId, request?.Motif, cancellationToken);
            _logger.LogInformation("Annonce {BienId} retirée par la modération.", bienId);
            return Ok(ModerationAdminDtoMapper.ToDto(decision));
        });
}
