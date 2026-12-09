using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Api.Dtos.Notaries;
using ImmoSphere.Domain.Exceptions.Notaries;
using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers.Notaries;

[ApiController]
[Route("api/notaries/association-requests")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class NotaryAssociationController : ControllerBase
{
    private readonly INotaryAssociationService _service;
    private readonly ILogger<NotaryAssociationController> _logger;

    public NotaryAssociationController(INotaryAssociationService service, ILogger<NotaryAssociationController> logger)
    {
        _service = service;
        _logger = logger;
    }

    /**
     * Route : GET /api/notaries/association-requests
     * Retourne les demandes reçues par le notaire connecté et leurs compteurs.
     */
    [HttpGet]
    [Authorize(Roles = RoleNames.Notaire)]
    public async Task<IActionResult> GetReceivedRequestsAsync()
    {
        var identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
            return Unauthorized(new { message = "Session invalide." });

        try
        {
            _logger.LogInformation("Nouvelle requête : Consultation des demandes d'association notaire");
            var requests = await _service.GetReceivedRequestsAsync(identityUserId);
            return Ok(requests);
        }
        catch (UnauthorizedAccessException e)
        {
            return StatusCode(403, new { message = e.Message });
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Erreur serveur lors de la consultation des demandes d'association notaire");
            return Problem("Une erreur interne est survenue.");
        }
    }

    [HttpGet("{requestId:guid}")]
    [Authorize(Roles = RoleNames.Notaire)]
    public async Task<IActionResult> GetRequestDetailAsync(Guid requestId)
    {
        var identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
            return Unauthorized(new { message = "Session invalide." });

        try
        {
            return Ok(await _service.GetRequestDetailAsync(identityUserId, requestId));
        }
        catch (ArgumentException e)
        {
            return BadRequest(new { message = e.Message });
        }
        catch (UnauthorizedAccessException e)
        {
            return StatusCode(403, new { message = e.Message });
        }
        catch (KeyNotFoundException e)
        {
            return NotFound(new { message = e.Message });
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Erreur serveur lors de la consultation d'une demande d'association notaire");
            return Problem("Une erreur interne est survenue.");
        }
    }

    [HttpPut("{requestId:guid}/status")]
    [Authorize(Roles = RoleNames.Notaire)]
    public async Task<IActionResult> UpdateStatusAsync(Guid requestId, [FromBody] NotaryAssociationDecisionDto request)
    {
        var identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
            return Unauthorized(new { message = "Session invalide." });

        try
        {
            _logger.LogInformation("Nouvelle requête : Traitement d'une demande d'association notaire");
            return Ok(await _service.UpdateStatusAsync(identityUserId, requestId, request.Action));
        }
        catch (ArgumentException e)
        {
            return BadRequest(new { message = e.Message });
        }
        catch (UnauthorizedAccessException e)
        {
            return StatusCode(403, new { message = e.Message });
        }
        catch (KeyNotFoundException e)
        {
            return NotFound(new { message = e.Message });
        }
        catch (NotaryAssociationAlreadyProcessedException e)
        {
            return Conflict(new { message = e.Message });
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Erreur serveur lors du traitement d'une demande d'association notaire");
            return Problem("Une erreur interne est survenue.");
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] NotaryAssociationRequestDto request)
    {
        var identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
            return Unauthorized(new { message = "Session invalide." });

        try
        {
            var receipt = await _service.CreateAsync(identityUserId, request.NotaryId, request.BienId, request.Message);
            return Ok(receipt);
        }
        catch (ArgumentException e)
        {
            return BadRequest(new { message = e.Message });
        }
        catch (UnauthorizedAccessException e)
        {
            return StatusCode(403, new { message = e.Message });
        }
        catch (KeyNotFoundException e)
        {
            return NotFound(new { message = e.Message });
        }
        catch (NotaryAssociationConflictException e)
        {
            return Conflict(new { message = e.Message });
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Erreur serveur lors de l'envoi d'une demande au notaire");
            return Problem("Une erreur interne est survenue.");
        }
    }
}
