using ImmoSphere.Api.Dtos.Admin;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers.Admin;

/// <summary>Contrôle d'accès à l'espace administrateur pour les gardes et la redirection après connexion.</summary>
[Route("api/admin/acces")]
public sealed class AdminAccesController : AdminControllerBase
{
    private readonly IAdminAccesService _accesService;

    public AdminAccesController(
        IAdminAccesService accesService,
        ILogger<AdminAccesController> logger)
        : base(logger)
    {
        _accesService = accesService;
    }

    [HttpGet]
    [ProducesResponseType<AccesAdminResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    public Task<IActionResult> GetAcces(CancellationToken cancellationToken) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            var acces = await _accesService.ExigerAccesAsync(identityUserId, cancellationToken);
            return Ok(AdminDtoMapper.ToDto(acces));
        });
}
