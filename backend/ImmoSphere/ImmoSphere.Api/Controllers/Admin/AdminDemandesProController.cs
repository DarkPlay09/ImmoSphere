using ImmoSphere.Api.Dtos.Admin;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers.Admin;

/// <summary>
/// Validation des demandes professionnelles (UC 39, US 39.1 et 39.2) : création d'agence
/// (<c>type = agence</c>, référence entière) et vérification notaire (<c>type = notaire</c>, référence GUID).
/// </summary>
[Route("api/admin/demandes-pro")]
public sealed class AdminDemandesProController : AdminControllerBase
{
    private readonly IDemandesProService _service;
    private readonly ILogger<AdminDemandesProController> _logger;

    public AdminDemandesProController(IDemandesProService service, ILogger<AdminDemandesProController> logger)
        : base(logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType<PageDemandesProResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    public Task<IActionResult> List(
        [FromQuery] string? recherche = null,
        [FromQuery] string? statut = "en_attente",
        [FromQuery] int page = 1,
        [FromQuery] int taillePage = ReglesModerationAdmin.TaillePageParDefaut,
        CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
            Ok(ContenusAdminDtoMapper.ToDto(
                await _service.ListAsync(identityUserId, recherche, statut, page, taillePage, cancellationToken))));

    [HttpGet("{type}/{reference}")]
    [ProducesResponseType<DemandeProDetailResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetDetail(string type, string reference, CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
            Ok(ContenusAdminDtoMapper.ToDto(
                await _service.GetDetailAsync(identityUserId, type, reference, cancellationToken))));

    /// <summary>Ouvre un justificatif : jamais public, servi uniquement à un administrateur.</summary>
    [HttpGet("{type}/{reference}/justificatifs/{justificatifId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetJustificatif(
        string type,
        string reference,
        int justificatifId,
        CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            var fichier = await _service.GetJustificatifAsync(identityUserId, type, reference, justificatifId, cancellationToken);
            Response.Headers.CacheControl = "no-store";
            Response.Headers.XContentTypeOptions = "nosniff";
            return File(fichier.Contenu, fichier.TypeContenu, fichier.NomFichier);
        });

    [HttpPost("{type}/{reference}/accepter")]
    [ProducesResponseType<DecisionDemandeProDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiDemandeProConflictError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Accepter(string type, string reference, CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            var decision = await _service.AccepterAsync(identityUserId, type, reference, cancellationToken);
            _logger.LogInformation("Demande professionnelle {Type} acceptée.", type);
            return Ok(ContenusAdminDtoMapper.ToDto(decision));
        });

    [HttpPost("{type}/{reference}/refuser")]
    [ProducesResponseType<DecisionDemandeProDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiDemandeProConflictError>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Refuser(
        string type,
        string reference,
        [FromBody] RefusDemandeProRequestDto? request,
        CancellationToken cancellationToken = default) =>
        ExecuteAdminAsync(async identityUserId =>
        {
            var decision = await _service.RefuserAsync(identityUserId, type, reference, request?.Motif, cancellationToken);
            _logger.LogInformation("Demande professionnelle {Type} refusée.", type);
            return Ok(ContenusAdminDtoMapper.ToDto(decision));
        });
}
