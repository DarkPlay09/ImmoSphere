using ImmoSphere.Api.Dtos.GestionAgence;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Page « Mon profil » de l'espace agence (UC26, US 26.10) : ouverte à tout agent d'une agence, gestionnaire ou non.
/// L'utilisateur vient toujours du jeton ; un utilisateur sans agence reçoit 404 <c>AGENCE_NOT_FOUND</c>.
/// </summary>
[Route("api/gestion/agence/mon-profil")]
public class GestionProfilAgentController : GestionAgenceControllerBase
{
    private readonly IProfilAgentService _service;

    public GestionProfilAgentController(IProfilAgentService service, ILogger<GestionProfilAgentController> logger)
        : base(logger)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType<ProfilAgentResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiError>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetProfil(CancellationToken cancellationToken) =>
        ExecuteAsync(async identityUserId =>
            Ok(ProfilAgentDtoMapper.ToDto(await _service.GetProfilAsync(identityUserId, cancellationToken))));
}
