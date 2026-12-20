using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Annonces de l'agence de l'agent gestionnaire connecté (UC26, US 26.3) : celles de tous ses agents.
/// L'agence vient toujours du jeton, jamais de l'URL ni des paramètres.
/// </summary>
[Route("api/gestion/agence/annonces")]
public class GestionAnnoncesAgenceController : GestionAgenceControllerBase
{
    private readonly IAnnoncesAgenceService _service;

    public GestionAnnoncesAgenceController(IAnnoncesAgenceService service, ILogger<GestionAnnoncesAgenceController> logger)
        : base(logger)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType<AnnoncesAgenceResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetAnnonces(
        [FromQuery] AnnoncesAgenceQueryDto query,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            var filtres = new FiltresAnnoncesAgence(
                query.Q, query.Agent, query.Statut, query.Transaction, query.Type, query.Tri, query.Page, query.PageSize);
            var page = await _service.ListAnnoncesAsync(identityUserId, filtres, cancellationToken);
            return Ok(AnnoncesAgenceDtoMapper.ToDto(page));
        });

    [HttpPut("{bienId:int}/agent")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> ReattribuerAgent(
        int bienId,
        [FromBody] ReattribuerAgentAnnonceRequestDto request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            var statut = await _service.ReattribuerAgentAsync(identityUserId, bienId, request.AgentId, cancellationToken);
            return statut switch
            {
                StatutReattributionAnnonceAgence.Reattribuee => NoContent(),
                StatutReattributionAnnonceAgence.AnnonceIntrouvable =>
                    NotFound(new ApiError(ApiErrorCodes.BienNotFound, "Annonce introuvable dans cette agence.")),
                StatutReattributionAnnonceAgence.AgentHorsAgence =>
                    BadRequest(new ApiError(ApiErrorCodes.AgentNotInAgency, "L'agent choisi n'appartient pas à cette agence.")),
                StatutReattributionAnnonceAgence.AgentInactif =>
                    Conflict(new ApiError(ApiErrorCodes.AgentNotActive, "L'agent choisi n'est pas encore actif.")),
                _ => throw new InvalidOperationException("Statut de réattribution inattendu."),
            };
        });

    [HttpPost("{bienId:int}/annuler-vente")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> AnnulerVente(
        int bienId,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            var statut = await _service.AnnulerVenteAsync(identityUserId, bienId, cancellationToken);
            return statut switch
            {
                StatutAnnulationVenteAgence.Annulee => NoContent(),
                StatutAnnulationVenteAgence.AnnonceIntrouvable =>
                    NotFound(new ApiError(ApiErrorCodes.BienNotFound, "Annonce introuvable dans cette agence.")),
                StatutAnnulationVenteAgence.BienNonVendu =>
                    Conflict(new ApiError(ApiErrorCodes.BienSoldOnly, "Seul un bien à l'état vendu peut voir sa vente annulée.")),
                StatutAnnulationVenteAgence.EtatReferenceIntrouvable =>
                    StatusCode(StatusCodes.Status500InternalServerError,
                        new ApiError("COMMERCIAL_STATUS_NOT_CONFIGURED", "L'état commercial disponible n'est pas configuré.")),
                _ => throw new InvalidOperationException("Statut d'annulation de vente inattendu."),
            };
        });
}
