using ImmoSphere.Api.Dtos.Admin;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers.Admin;

/// <summary>Tableau de bord administrateur et compteurs des badges du menu latéral.</summary>
[Route("api/admin")]
public sealed class AdminTableauDeBordController : AdminControllerBase
{
    private readonly ITableauDeBordAdminService _service;

    public AdminTableauDeBordController(ITableauDeBordAdminService service, ILogger<AdminTableauDeBordController> logger)
        : base(logger)
    {
        _service = service;
    }

    [HttpGet("tableau-de-bord")]
    [ProducesResponseType<TableauDeBordAdminResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    public Task<IActionResult> GetDashboard(CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
            Ok(ContenusAdminDtoMapper.ToDto(await _service.GetAsync(identityUserId, cancellationToken))));

    [HttpGet("compteurs")]
    [ProducesResponseType<CompteursAdminDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    public Task<IActionResult> GetCounters(CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
            Ok(ContenusAdminDtoMapper.ToDto(await _service.GetCompteursAsync(identityUserId, cancellationToken))));
}
