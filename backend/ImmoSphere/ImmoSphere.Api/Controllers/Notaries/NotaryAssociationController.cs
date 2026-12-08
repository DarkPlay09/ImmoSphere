using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Api.Dtos.Notaries;
using ImmoSphere.Domain.Exceptions.Notaries;
using ImmoSphere.Domain.Services.Interfaces;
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
