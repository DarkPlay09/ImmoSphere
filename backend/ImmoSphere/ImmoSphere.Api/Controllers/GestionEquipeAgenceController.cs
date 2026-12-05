using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Équipe de l'agence de l'agent gestionnaire connecté (UC26, US 26.2).
/// L'agence vient toujours du jeton, jamais de l'URL ni des paramètres.
/// </summary>
[Route("api/gestion/agence/equipe")]
public class GestionEquipeAgenceController : GestionAgenceControllerBase
{
    private readonly IEquipeAgenceService _service;

    public GestionEquipeAgenceController(IEquipeAgenceService service, ILogger<GestionEquipeAgenceController> logger)
        : base(logger)
    {
        _service = service;
    }

    /// <param name="q">Texte cherché dans le nom, le prénom et l'e-mail (sans casse).</param>
    /// <param name="role"><c>AGENT_GESTIONNAIRE</c> ou <c>AGENT_IMMOBILIER</c> ; vide pour tous les rôles.</param>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<MembreEquipeResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetEquipe(
        [FromQuery] string? q,
        [FromQuery] string? role,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
        {
            var membres = await _service.ListMembresAsync(identityUserId, q, role, cancellationToken);
            return Ok(membres.Select(EquipeAgenceDtoMapper.ToDto).ToList());
        });
}
