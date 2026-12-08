using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Api.Dtos.Avis;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>Avis des agents d'une agence et note moyenne (UC9), consultables sans connexion.</summary>
[ApiController]
[Route("api/agences/{agenceId:int}/avis")]
public class AvisController : ControllerBase
{
    private readonly IAvisService _avisService;
    private readonly ILogger<AvisController> _logger;
    private readonly ISignalementAvisService? _signalementService;

    public AvisController(
        IAvisService avisService,
        ILogger<AvisController> logger,
        ISignalementAvisService? signalementService = null)
    {
        _avisService = avisService;
        _logger = logger;
        _signalementService = signalementService;
    }

    /// <summary>Une page d'avis de l'agence, avec la note moyenne et la répartition de tous ses avis.</summary>
    [HttpGet]
    [ProducesResponseType<AvisPageDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AvisPageDto>> GetByAgence(
        int agenceId,
        [FromQuery] AvisQuery query,
        CancellationToken cancellationToken)
    {
        if (!AvisQueryParser.TryParse(query, out int page, out int taillePage, out var erreur))
        {
            _logger.LogInformation("Avis de l'agence {AgenceId} refusés : {Code}", agenceId, erreur.Code);
            return BadRequest(erreur);
        }

        try
        {
            var resultat = await _avisService.GetByAgenceAsync(agenceId, page, taillePage, cancellationToken);

            _logger.LogInformation(
                "Avis de l'agence {AgenceId} (page {Page}, taille {TaillePage}) : {Nombre} avis sur {Total}",
                agenceId,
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
            _logger.LogInformation("Avis de l'agence {AgenceId} refusés : {Parametre} invalide", agenceId, ex.Parametre);
            return BadRequest(new ApiError(AvisQueryParser.CodeErreur(ex.Parametre), ex.Message));
        }
        catch (AgenceNotFoundException ex)
        {
            _logger.LogWarning("Avis demandés pour l'agence {AgenceId} introuvable", ex.AgenceId);
            return NotFound(new ApiError(ApiErrorCodes.AgenceNotFound, ex.Message));
        }
    }
}
