using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Profil de l'agence de l'agent gestionnaire connecté (UC26, US 26.1).
/// L'agence vient toujours du jeton (utilisateur → agence), jamais de l'URL ni du corps.
/// </summary>
[Route("api/gestion/agence")]
public class GestionAgenceController : GestionAgenceControllerBase
{
    private readonly IGestionAgenceService _service;
    private readonly ConfigurationAnnonces _configuration;
    private readonly ILogger<GestionAgenceController> _logger;

    public GestionAgenceController(
        IGestionAgenceService service,
        ConfigurationAnnonces configuration,
        ILogger<GestionAgenceController> logger)
        : base(logger)
    {
        _service = service;
        _configuration = configuration;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType<ProfilAgenceResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetProfil(CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
            Ok(GestionAgenceDtoMapper.ToDto(await _service.GetProfilAsync(identityUserId, cancellationToken))));

    [HttpPut]
    [ProducesResponseType<ProfilAgenceResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> UpdateProfil(
        [FromBody] ProfilAgenceRequestDto request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            var profil = await _service.UpdateProfilAsync(
                identityUserId,
                GestionAgenceDtoMapper.ToDomain(request),
                cancellationToken);

            _logger.LogInformation("Profil de l'agence {AgenceId} modifié", profil.Id);
            return Ok(GestionAgenceDtoMapper.ToDto(profil));
        });

    [HttpPut("logo")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<ProfilAgenceResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    public Task<IActionResult> ReplaceLogo(
        [FromForm] DepotLogoAgenceRequestDto request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            if (request.Fichier.Length > _configuration.TaillePhotoMaximumOctets)
            {
                throw new ProfilAgenceInvalideException(RegleProfilAgence.LogoTropVolumineux, "Le logo est trop volumineux.");
            }

            await using Stream input = request.Fichier.OpenReadStream();
            using var buffer = new MemoryStream();
            await input.CopyToAsync(buffer, cancellationToken);

            var profil = await _service.ReplaceLogoAsync(
                identityUserId,
                buffer.ToArray(),
                request.Fichier.ContentType,
                cancellationToken);

            _logger.LogInformation("Logo de l'agence {AgenceId} remplacé", profil.Id);
            return Ok(GestionAgenceDtoMapper.ToDto(profil));
        });

    [HttpDelete("logo")]
    [ProducesResponseType<ProfilAgenceResponseDto>(StatusCodes.Status200OK)]
    public Task<IActionResult> DeleteLogo(CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            var profil = await _service.DeleteLogoAsync(identityUserId, cancellationToken);

            _logger.LogInformation("Logo de l'agence {AgenceId} supprimé", profil.Id);
            return Ok(GestionAgenceDtoMapper.ToDto(profil));
        });
}
