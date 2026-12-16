
using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

[ApiController]
[Route("api/property-view-history")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class HistoriqueConsultationBienController : ControllerBase
{
    private readonly IHistoriqueConsultationBienService _service;

    public HistoriqueConsultationBienController(
        IHistoriqueConsultationBienService service)
    {
        _service = service;
    }

    [HttpGet]
    public Task<IActionResult> GetHistory(
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(async identityUserId =>
        {
            var consultations = await _service.GetRecentAsync(
                identityUserId,
                cancellationToken);

            return Ok(consultations.Select(consultation => new
            {
                propertyId = consultation.BienId,
                viewedAt = consultation.ConsulteLeUtc
            }).ToArray());
        });
    }

    [HttpPost("{bienId:int}")]
    public Task<IActionResult> RecordConsultation(
        int bienId,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(async identityUserId =>
        {
            await _service.RecordAsync(
                identityUserId,
                bienId,
                cancellationToken);

            return NoContent();
        });
    }

    [HttpDelete]
    public Task<IActionResult> ClearHistory(
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(async identityUserId =>
        {
            await _service.ClearAsync(
                identityUserId,
                cancellationToken);

            return NoContent();
        });
    }

    private async Task<IActionResult> ExecuteAsync(
        Func<string, Task<IActionResult>> action)
    {
        var identityUserId = User.FindFirst(
            JwtRegisteredClaimNames.Sub)?.Value;

        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            return Unauthorized(new
            {
                message = "Session invalide."
            });
        }

        try
        {
            return await action(identityUserId);
        }
        catch (UnauthorizedAccessException exception)
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = exception.Message });
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return BadRequest(new
            {
                message = exception.Message
            });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new
            {
                message = exception.Message
            });
        }
    }
}
