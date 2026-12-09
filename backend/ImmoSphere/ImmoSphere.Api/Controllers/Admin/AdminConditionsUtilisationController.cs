using ImmoSphere.Api.Dtos.Admin;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers.Admin;

/// <summary>Gestion des conditions d'utilisation : brouillon non public puis publication (UC 36, US 36.1 à 36.3).</summary>
[Route("api/admin/conditions-utilisation")]
public sealed class AdminConditionsUtilisationController : AdminControllerBase
{
    private readonly IConditionsUtilisationService _service;
    private readonly ILogger<AdminConditionsUtilisationController> _logger;

    public AdminConditionsUtilisationController(
        IConditionsUtilisationService service,
        ILogger<AdminConditionsUtilisationController> logger)
        : base(logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType<EtatConditionsResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    public Task<IActionResult> Get(CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
            Ok(ContenusAdminDtoMapper.ToDto(await _service.GetEtatAsync(identityUserId, cancellationToken))));

    [HttpPut("brouillon")]
    [ProducesResponseType<VersionConditionsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    public Task<IActionResult> SaveDraft(
        [FromBody] BrouillonConditionsRequestDto? request,
        CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            var brouillon = await _service.EnregistrerBrouillonAsync(identityUserId, request?.Contenus, cancellationToken);
            return Ok(ContenusAdminDtoMapper.ToDto(brouillon));
        });

    [HttpPost("publier")]
    [ProducesResponseType<VersionConditionsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Publish(CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            var version = await _service.PublierAsync(identityUserId, cancellationToken);
            _logger.LogInformation("Conditions d'utilisation publiées (version {VersionId}).", version.Id);
            return Ok(ContenusAdminDtoMapper.ToDto(version));
        });
}
