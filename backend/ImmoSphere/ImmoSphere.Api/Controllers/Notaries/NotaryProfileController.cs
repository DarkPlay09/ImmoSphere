using System.Security.Claims;
using ImmoSphere.Api.Dtos.Notaries;
using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Api.Controllers.Notaries;

[ApiController]
[Authorize(Roles = RoleNames.Notaire)]
[Route("api/profile/notary")]
public class NotaryProfileController : ControllerBase
{
    private readonly INotaryProfileService _service;
    private readonly ILogger<NotaryProfileController> _logger;

    public NotaryProfileController(INotaryProfileService service, ILogger<NotaryProfileController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    public Task<IActionResult> Get() => Execute(async id => Ok(await _service.GetAsync(id)));

    [HttpGet("provinces")]
    public Task<IActionResult> Provinces() => Execute(async id => Ok(await _service.GetProvincesAsync()));

    [HttpPut]
    public Task<IActionResult> Save([FromBody] NotaryProfileRequestDto profile) =>
        Execute(async id => Ok(await _service.SaveAsync(id, profile.ToDomain())));

    [HttpPost("verification")]
    public Task<IActionResult> RequestVerification() => Execute(async id =>
    {
        await _service.RequestVerificationAsync(id);
        return Ok();
    });

    private async Task<IActionResult> Execute(Func<string, Task<IActionResult>> action)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(id)) return Unauthorized();
        try { return await action(id); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (ArgumentException e) { return BadRequest(new { message = e.Message }); }
        catch (DbUpdateConcurrencyException e)
        {
            _logger.LogWarning(e, "Modification du profil notaire impossible.");
            return Conflict(new { message = "Rechargez le profil et réessayez." });
        }
        catch (DbUpdateException e)
        {
            _logger.LogError(e, "Erreur de persistance du profil notaire.");
            return Problem("Une erreur interne est survenue.");
        }
    }
}
