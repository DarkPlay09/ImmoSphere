using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Api.Dtos.Avis;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Avis du vendeur d'un bien (l'utilisateur qui l'a publié) et sa note moyenne (UC9), consultables sans connexion.
/// Même réponse que <see cref="AvisController"/> pour une agence.
/// </summary>
[ApiController]
[Route("api/biens/{bienId:int}/avis")]
public class BienAvisController : ControllerBase
{
    private readonly IAvisService _avisService;
    private readonly ILogger<BienAvisController> _logger;
    private readonly ISignalementAvisService? _signalementService;

    public BienAvisController(
        IAvisService avisService,
        ILogger<BienAvisController> logger,
        ISignalementAvisService? signalementService = null)
    {
        _avisService = avisService;
        _logger = logger;
        _signalementService = signalementService;
    }

    /// <summary>Une page d'avis du vendeur du bien, avec la note moyenne et la répartition de tous ses avis.</summary>
    [HttpGet]
    [ProducesResponseType<AvisPageDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AvisPageDto>> GetByBien(
        int bienId,
        [FromQuery] AvisQuery query,
        CancellationToken cancellationToken)
    {
        if (!AvisQueryParser.TryParse(query, out int page, out int taillePage, out var erreur))
        {
            _logger.LogInformation("Avis du bien {BienId} refusés : {Code}", bienId, erreur.Code);
            return BadRequest(erreur);
        }

        try
        {
            var resultat = await _avisService.GetByBienAsync(bienId, page, taillePage, cancellationToken);

            _logger.LogInformation(
                "Avis du vendeur du bien {BienId} (page {Page}, taille {TaillePage}) : {Nombre} avis sur {Total}",
                bienId,
                page,
                taillePage,
                resultat.Avis.Count,
                resultat.Resume.NombreAvis);

            var avisSignales = _signalementService is null || resultat.Avis.Count == 0
                ? null
                : await _signalementService.GetAvisSignalesParUtilisateurAsync(
                    User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value,
                    resultat.Avis.Select(a => a.Id).ToArray(),
                    cancellationToken);

            return Ok(AvisDtoMapper.ToDto(resultat, avisSignales));
        }
        catch (PaginationAvisInvalideException ex)
        {
            _logger.LogInformation("Avis du bien {BienId} refusés : {Parametre} invalide", bienId, ex.Parametre);
            return BadRequest(new ApiError(AvisQueryParser.CodeErreur(ex.Parametre), ex.Message));
        }
        catch (BienNotFoundException ex)
        {
            _logger.LogWarning("Avis demandés pour le bien {BienId} introuvable ou non publié", ex.BienId);
            return NotFound(new ApiError(ApiErrorCodes.BienNotFound, ex.Message));
        }
    }
}
