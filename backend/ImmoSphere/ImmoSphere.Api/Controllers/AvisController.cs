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

    public AvisController(IAvisService avisService, ILogger<AvisController> logger)
    {
        _avisService = avisService;
        _logger = logger;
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

            return Ok(AvisDtoMapper.ToDto(resultat));
        }
        catch (PaginationAvisInvalideException ex)
        {
            _logger.LogInformation("Avis de l'agence {AgenceId} refusés : {Parametre} invalide", agenceId, ex.Parametre);
            return BadRequest(new ApiError(CodeErreur(ex.Parametre), ex.Message));
        }
        catch (AgenceNotFoundException ex)
        {
            _logger.LogWarning("Avis demandés pour l'agence {AgenceId} introuvable", ex.AgenceId);
            return NotFound(new ApiError(ApiErrorCodes.AgenceNotFound, ex.Message));
        }
    }

    private static string CodeErreur(ParametrePaginationAvis parametre) => parametre switch
    {
        ParametrePaginationAvis.Page => ApiErrorCodes.InvalidPage,
        _ => ApiErrorCodes.InvalidPageSize,
    };
}
