using ImmoSphere.Api.Dtos.Avis;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Signalement d'un avis client depuis l'espace de gestion de l'agence (US 23.2).
/// L'agence est toujours déduite de la session du gestionnaire via <see cref="GestionAgenceControllerBase"/>.
/// </summary>
[Route("api/gestion/agence/avis")]
public class GestionSignalementAvisAgenceController : GestionAgenceControllerBase
{
    private readonly ISignalementAvisService _service;
    private readonly ILogger<GestionSignalementAvisAgenceController> _logger;

    public GestionSignalementAvisAgenceController(
        ISignalementAvisService service,
        ILogger<GestionSignalementAvisAgenceController> logger)
        : base(logger)
    {
        _service = service;
        _logger = logger;
    }

    /// <summary>Enregistre le signalement d'un avis concernant l'agence du gestionnaire connecté.</summary>
    [HttpPost("{avisId:int}/signalement")]
    [ProducesResponseType<SignalementAvisResponseDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Signaler(
        int avisId,
        [FromBody] SignalerAvisRequestDto? request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            try
            {
                var signalement = await _service.SignalerParAgenceAsync(
                    identityUserId,
                    avisId,
                    request?.Motif,
                    request?.Commentaire,
                    cancellationToken);

                _logger.LogInformation(
                    "Signalement agence enregistré sur l'avis {AvisId} (motif {Motif})",
                    avisId,
                    signalement.Motif);
                return StatusCode(StatusCodes.Status201Created, SignalementAvisDtoMapper.ToDto(signalement));
            }
            catch (SignalementAvisInvalideException ex)
            {
                _logger.LogInformation("Signalement agence refusé sur l'avis {AvisId} : {Regle}", avisId, ex.Regle);
                return BadRequest(new ApiError(SignalementAvisDtoMapper.CodeErreur(ex.Regle), ex.Message));
            }
            catch (AvisSignalementIntrouvableException ex)
            {
                _logger.LogInformation("Signalement agence refusé sur l'avis {AvisId} : introuvable", avisId);
                return NotFound(new ApiError(ApiErrorCodes.AvisNotFound, ex.Message));
            }
            catch (AvisDejaSignaleException ex)
            {
                _logger.LogInformation("Signalement agence refusé sur l'avis {AvisId} : déjà signalé", avisId);
                return Conflict(new ApiError(ApiErrorCodes.AvisAlreadyReported, ex.Message));
            }
        });
}
