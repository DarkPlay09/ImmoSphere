using ImmoSphere.Api.Dtos.Admin;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ImmoSphere.Api.Controllers.Admin;

/// <summary>
/// Consultation de toutes les annonces et suppression directe par un administrateur sans signalement préalable (KAN-450).
/// </summary>
[Route("api/admin/annonces")]
public sealed class AdminAnnoncesController : AdminControllerBase
{
    private readonly IAnnoncesAdminService _service;

    public AdminAnnoncesController(
        IAnnoncesAdminService service,
        ILogger<AdminAnnoncesController> logger)
        : base(logger)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType<PageAnnoncesAdminResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    public Task<IActionResult> List(
        [FromQuery] string? recherche = null,
        [FromQuery] string? etat = "tous",
        [FromQuery] int? agenceId = null,
        [FromQuery] string? signalement = "tous",
        [FromQuery] int page = 1,
        [FromQuery] int taillePage = ReglesModerationAdmin.TaillePageParDefaut,
        CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            var filtres = new FiltresAnnoncesAdmin(recherche, etat, agenceId, signalement, page, taillePage);
            var resultat = await _service.ListAsync(identityUserId, filtres, cancellationToken);
            return Ok(AnnoncesAdminDtoMapper.ToDto(resultat));
        });

    [HttpDelete("{bienId:int}")]
    [ProducesResponseType<DecisionModerationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Supprimer(
        int bienId,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] MotifModerationRequestDto? request = null,
        CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            var decision = await _service.SupprimerAnnonceAsync(
                identityUserId, bienId, request?.Motif, cancellationToken);
            return Ok(ModerationAdminDtoMapper.ToDto(decision));
        });
}
