using ImmoSphere.Api.Dtos.Admin;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers.Admin;

/// <summary>Modération des avis signalés (UC 34, US 34.1 à 34.3).</summary>
[Route("api/admin/avis-signales")]
public sealed class AdminAvisSignalesController : AdminControllerBase
{
    private readonly IModerationAvisService _service;
    private readonly ILogger<AdminAvisSignalesController> _logger;

    public AdminAvisSignalesController(
        IModerationAvisService service,
        ILogger<AdminAvisSignalesController> logger)
        : base(logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType<PageAvisSignalesResponseDto>(StatusCodes.Status200OK)]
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

    [HttpGet("{avisId:int}")]
    [ProducesResponseType<AvisSignaleDetailResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetDetail(int avisId, CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            var detail = await _service.GetDetailAsync(identityUserId, avisId, cancellationToken);
            return Ok(ModerationAdminDtoMapper.ToDto(detail));
        });

    [HttpPost("{avisId:int}/supprimer")]
    [ProducesResponseType<ResultatSuppressionAvisResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiModerationConflictError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Supprimer(
        int avisId,
        [FromBody] MotifModerationRequestDto? request,
        CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            var resultat = await _service.SupprimerAvisAsync(
                identityUserId, avisId, request?.Motif, cancellationToken);
            _logger.LogInformation("Avis {AvisId} supprimé par la modération.", avisId);
            return Ok(ModerationAdminDtoMapper.ToDto(resultat));
        });
}
