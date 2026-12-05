using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Api.Dtos.Avis;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Signalement d'un avis public par un utilisateur connecté (US 9.3).
/// L'utilisateur vient toujours du jeton, jamais du corps de la requête.
/// </summary>
[ApiController]
[Route("api/avis")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class SignalementAvisController : ControllerBase
{
    private readonly ISignalementAvisService _service;
    private readonly ILogger<SignalementAvisController> _logger;

    public SignalementAvisController(
        ISignalementAvisService service,
        ILogger<SignalementAvisController> logger)
    {
        _service = service;
        _logger = logger;
    }

    /// <summary>Enregistre un signalement en attente de modération sur un avis public.</summary>
    [HttpPost("{avisId:int}/signalement")]
    [ProducesResponseType<SignalementAvisResponseDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Signaler(
        int avisId,
        [FromBody] SignalerAvisRequestDto? request,
        CancellationToken cancellationToken)
    {
        string? identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            return Unauthorized(new ApiError(ApiErrorCodes.AuthenticationRequired, "Session invalide."));
        }

        try
        {
            var signalement = await _service.SignalerPublicAsync(
                identityUserId,
                avisId,
                request?.Motif,
                request?.Commentaire,
                cancellationToken);

            _logger.LogInformation("Signalement enregistré sur l'avis {AvisId} (motif {Motif})", avisId, signalement.Motif);
            return StatusCode(StatusCodes.Status201Created, SignalementAvisDtoMapper.ToDto(signalement));
        }
        catch (SignalementAvisInvalideException ex)
        {
            _logger.LogInformation("Signalement refusé sur l'avis {AvisId} : {Regle}", avisId, ex.Regle);
            return BadRequest(new ApiError(SignalementAvisDtoMapper.CodeErreur(ex.Regle), ex.Message));
        }
        catch (AvisSignalementIntrouvableException ex)
        {
            _logger.LogInformation("Signalement refusé sur l'avis {AvisId} : introuvable", avisId);
            return NotFound(new ApiError(ApiErrorCodes.AvisNotFound, ex.Message));
        }
        catch (SignalementPropreAvisException ex)
        {
            _logger.LogInformation("Signalement refusé sur l'avis {AvisId} : propre avis", avisId);
            return Conflict(new ApiError(ApiErrorCodes.CannotReportOwnReview, ex.Message));
        }
        catch (AvisDejaSignaleException ex)
        {
            _logger.LogInformation("Signalement refusé sur l'avis {AvisId} : déjà signalé", avisId);
            return Conflict(new ApiError(ApiErrorCodes.AvisAlreadyReported, ex.Message));
        }
    }
}
