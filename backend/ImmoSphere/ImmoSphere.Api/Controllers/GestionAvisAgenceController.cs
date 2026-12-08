using ImmoSphere.Api.Dtos.Avis;
using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Avis clients et réponses officielles de l'agence de l'agent gestionnaire connecté (UC26, US 26.6 + UC23).
/// L'agence vient toujours du jeton, jamais de l'URL ni des paramètres.
/// </summary>
[Route("api/gestion/agence/avis")]
public class GestionAvisAgenceController : GestionAgenceControllerBase
{
    private readonly IAvisGestionAgenceService _service;
    private readonly ILogger<GestionAvisAgenceController> _logger;
    private readonly ISignalementAvisService? _signalementService;

    public GestionAvisAgenceController(
        IAvisGestionAgenceService service,
        ILogger<GestionAvisAgenceController> logger,
        ISignalementAvisService? signalementService = null)
        : base(logger)
    {
        _service = service;
        _logger = logger;
        _signalementService = signalementService;
    }

    /// <param name="q">Texte cherché dans le prénom de l'auteur, le commentaire et la localité du bien (sans casse).</param>
    /// <param name="statut">Filtre d'état : <c>tous</c>, <c>sans_reponse</c> ou <c>avec_reponse</c>.</param>
    /// <param name="query">Page (1 par défaut) et taille de page (10 par défaut, 50 au plus), comme pour les avis publics.</param>
    [HttpGet]
    [ProducesResponseType<AvisGestionPageResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetAvis(
        [FromQuery] string? q,
        [FromQuery] string? statut,
        [FromQuery] AvisQuery query,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            if (!AvisQueryParser.TryParse(query, out int page, out int taillePage, out var erreur))
            {
                return BadRequest(erreur);
            }

            try
            {
                var resultat = await _service.GetAvisAsync(identityUserId, q, statut, page, taillePage, cancellationToken);
                var avisSignales = _signalementService is null || resultat.Avis.Count == 0
                    ? null
                    : await _signalementService.GetAvisSignalesParUtilisateurAsync(
                        identityUserId,
                        resultat.Avis.Select(a => a.Avis.Id).ToArray(),
                        cancellationToken);
                return Ok(AvisGestionAgenceDtoMapper.ToDto(resultat, avisSignales));
            }
            catch (PaginationAvisInvalideException ex)
            {
                return BadRequest(new ApiError(AvisQueryParser.CodeErreur(ex.Parametre), ex.Message));
            }
        });

    /// <summary>Publie l'unique réponse officielle de l'agence sous l'avis désigné.</summary>
    [HttpPost("{avisId:int}/reponse")]
    [ProducesResponseType<ReponseAvisResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> PublierReponse(
        int avisId,
        [FromBody] ReponseAvisRequestDto? request,
        CancellationToken cancellationToken) =>
        ExecuteReponseAsync(async identityUserId =>
        {
            var reponse = await _service.PublierReponseAsync(identityUserId, avisId, request?.Texte, cancellationToken);
            _logger.LogInformation("Réponse officielle publiée pour l'avis {AvisId}", avisId);
            return Ok(AvisGestionAgenceDtoMapper.ToDto(reponse));
        });

    /// <summary>Modifie la réponse officielle existante sur l'avis désigné.</summary>
    [HttpPut("{avisId:int}/reponse")]
    [ProducesResponseType<ReponseAvisResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> ModifierReponse(
        int avisId,
        [FromBody] ReponseAvisRequestDto? request,
        CancellationToken cancellationToken) =>
        ExecuteReponseAsync(async identityUserId =>
        {
            var reponse = await _service.ModifierReponseAsync(identityUserId, avisId, request?.Texte, cancellationToken);
            _logger.LogInformation("Réponse officielle modifiée pour l'avis {AvisId}", avisId);
            return Ok(AvisGestionAgenceDtoMapper.ToDto(reponse));
        });

    private Task<IActionResult> ExecuteReponseAsync(Func<string, Task<IActionResult>> action) =>
        ExecuteAsync(async identityUserId =>
        {
            try
            {
                return await action(identityUserId);
            }
            catch (ReponseAvisInvalideException ex)
            {
                string code = ex.Regle == RegleReponseAvis.TexteRequis
                    ? ApiErrorCodes.AvisReplyRequired
                    : ApiErrorCodes.AgenceTextTooLong;
                return BadRequest(new ApiError(code, ex.Message));
            }
            catch (AvisAgenceIntrouvableException ex)
            {
                return NotFound(new ApiError(ApiErrorCodes.AvisNotFound, ex.Message));
            }
            catch (ReponseAvisIntrouvableException ex)
            {
                return NotFound(new ApiError(ApiErrorCodes.AvisReplyNotFound, ex.Message));
            }
            catch (AvisDejaReponduException ex)
            {
                return Conflict(new ApiError(ApiErrorCodes.AvisAlreadyAnswered, ex.Message));
            }
        });
}
