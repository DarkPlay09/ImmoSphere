using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Profil de l'agence de l'agent gestionnaire connecté (UC26, US 26.1).
/// L'agence vient toujours du jeton (utilisateur → agence), jamais de l'URL ni du corps.
/// </summary>
[ApiController]
[Route("api/gestion/agence")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class GestionAgenceController : ControllerBase
{
    private readonly IGestionAgenceService _service;
    private readonly ConfigurationAnnonces _configuration;
    private readonly ILogger<GestionAgenceController> _logger;

    public GestionAgenceController(
        IGestionAgenceService service,
        ConfigurationAnnonces configuration,
        ILogger<GestionAgenceController> logger)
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

    /// <summary>Retrouve l'utilisateur du jeton et traduit les refus métier en codes d'erreur stables.</summary>
    private async Task<IActionResult> ExecuteAsync(Func<string, Task<IActionResult>> action)
    {
        string? identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            return Unauthorized(new ApiError(ApiErrorCodes.AuthenticationRequired, "Session invalide."));
        }

        try
        {
            return await action(identityUserId);
        }
        catch (AgenceManagerRequiredException ex)
        {
            _logger.LogWarning("Accès à l'espace de gestion refusé : utilisateur non gestionnaire");
            return StatusCode(StatusCodes.Status403Forbidden, new ApiError(ApiErrorCodes.AgenceManagerRequired, ex.Message));
        }
        catch (Exception ex) when (ex is AgenceNonRattacheeException or AgenceNotFoundException)
        {
            _logger.LogWarning("Agence du gestionnaire introuvable");
            return NotFound(new ApiError(ApiErrorCodes.AgenceNotFound, ex.Message));
        }
        catch (ProfilAgenceInvalideException ex)
        {
            _logger.LogInformation("Profil d'agence refusé : {Regle}", ex.Regle);
            return BadRequest(new ApiError(CodeErreur(ex.Regle), ex.Message));
        }
    }

    private static string CodeErreur(RegleProfilAgence regle) => regle switch
    {
        RegleProfilAgence.NomRequis => ApiErrorCodes.AgenceNameRequired,
        RegleProfilAgence.NomTropLong => ApiErrorCodes.AgenceNameTooLong,
        RegleProfilAgence.TexteTropLong => ApiErrorCodes.AgenceTextTooLong,
        RegleProfilAgence.DescriptionTropLongue => ApiErrorCodes.AgenceDescriptionTooLong,
        RegleProfilAgence.CodePostalInvalide => ApiErrorCodes.AgencePostalCodeInvalid,
        RegleProfilAgence.TelephoneInvalide => ApiErrorCodes.AgencePhoneInvalid,
        RegleProfilAgence.EmailInvalide => ApiErrorCodes.AgenceEmailInvalid,
        RegleProfilAgence.SiteWebInvalide => ApiErrorCodes.AgenceWebsiteInvalid,
        RegleProfilAgence.AnneeFondationInvalide => ApiErrorCodes.AgenceFoundedYearInvalid,
        RegleProfilAgence.ListeTropLongue => ApiErrorCodes.AgenceListTooLong,
        RegleProfilAgence.LogoInvalide => ApiErrorCodes.AgenceLogoInvalid,
        RegleProfilAgence.LogoTropVolumineux => ApiErrorCodes.AgenceLogoTooLarge,
        _ => ApiErrorCodes.AgenceValueUnknown,
    };
}
