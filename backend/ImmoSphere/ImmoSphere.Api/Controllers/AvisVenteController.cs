using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Api.Dtos.AchatsAvis;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Avis de l'utilisateur connecté sur le vendeur des biens qu'il a achetés (UC13).
/// L'utilisateur vient toujours du jeton, jamais de l'URL ni du corps.
/// </summary>
[ApiController]
[Route("api")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class AvisVenteController : ControllerBase
{
    private readonly IAvisVenteService _service;
    private readonly ILogger<AvisVenteController> _logger;

    public AvisVenteController(IAvisVenteService service, ILogger<AvisVenteController> logger)
    {
        _service = service;
        _logger = logger;
    }

    /// <summary>Biens achetés par l'utilisateur, du plus récent au plus ancien, avec son avis s'il existe.</summary>
    [HttpGet("mes-achats-avis")]
    [ProducesResponseType<List<AchatAvisDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    public Task<IActionResult> GetMesAchats(CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            var achats = await _service.GetMesAchatsAsync(identityUserId, cancellationToken);
            return Ok(achats.Select(AchatAvisDtoMapper.ToDto).ToList());
        });

    /// <summary>Publie l'avis de l'acheteur sur le vendeur de la vente.</summary>
    [HttpPost("ventes/{venteId:int}/avis")]
    [ProducesResponseType<AvisVenteDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Publier(
        int venteId,
        [FromBody] PublierAvisRequestDto request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            var avis = await _service.PublierAsync(
                identityUserId,
                venteId,
                request.Rating,
                request.Comment,
                cancellationToken);

            _logger.LogInformation("Avis {AvisId} publié pour la vente {VenteId}", avis.Id, venteId);
            return StatusCode(StatusCodes.Status201Created, AchatAvisDtoMapper.ToDto(avis));
        });

    /// <summary>Supprime l'avis de l'acheteur ; il peut ensuite en publier un nouveau.</summary>
    [HttpDelete("ventes/{venteId:int}/avis")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Supprimer(int venteId, CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            await _service.SupprimerAsync(identityUserId, venteId, cancellationToken);

            _logger.LogInformation("Avis de la vente {VenteId} supprimé", venteId);
            return NoContent();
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
        catch (AvisVenteInvalideException ex)
        {
            _logger.LogInformation("Avis refusé : {Regle}", ex.Regle);
            return BadRequest(new ApiError(CodeErreur(ex.Regle), ex.Message));
        }
        catch (VenteNotFoundException ex)
        {
            _logger.LogWarning("Vente {VenteId} introuvable pour l'utilisateur connecté", ex.VenteId);
            return NotFound(new ApiError(ApiErrorCodes.VenteNotFound, ex.Message));
        }
        catch (AvisAlreadyExistsException ex)
        {
            _logger.LogInformation("Avis déjà publié pour la vente {VenteId}", ex.VenteId);
            return Conflict(new ApiError(ApiErrorCodes.AvisAlreadyExists, ex.Message));
        }
        catch (AvisNotFoundException ex)
        {
            _logger.LogInformation("Aucun avis à supprimer pour la vente {VenteId}", ex.VenteId);
            return NotFound(new ApiError(ApiErrorCodes.AvisNotFound, ex.Message));
        }
    }

    private static string CodeErreur(RegleAvisVente regle) => regle switch
    {
        RegleAvisVente.CommentaireRequis => ApiErrorCodes.AvisCommentRequired,
        RegleAvisVente.CommentaireTropLong => ApiErrorCodes.AvisCommentTooLong,
        _ => ApiErrorCodes.AvisRatingInvalid,
    };
}
