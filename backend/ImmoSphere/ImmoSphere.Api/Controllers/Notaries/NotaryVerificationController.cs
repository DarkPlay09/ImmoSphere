using System.Security.Claims;
using ImmoSphere.Api.Dtos.Notaries;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Api.Controllers.Notaries;

[ApiController]
[Authorize(Roles = RoleNames.Administrateur)]
[Route("api/admin/notaries/verification")]
public class NotaryVerificationController : ControllerBase
{
    private readonly INotaryProfileService _service;
    private readonly IUserRepository _users;
    private readonly ILogger<NotaryVerificationController> _logger;

    public NotaryVerificationController(INotaryProfileService service, IUserRepository users,
        ILogger<NotaryVerificationController> logger)
    {
        _service = service;
        _users = users;
        _logger = logger;
    }

    private async Task<bool> IsAdministratorAsync()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return id != null && (await _users.GetAccountInfoAsync(id))?.Role == RoleNames.Administrateur;
    }

    [HttpGet]
    public async Task<IActionResult> GetRequests()
    {
        if (!await IsAdministratorAsync()) return Forbid();
        return Ok(await _service.GetRequestsAsync());
    }

    [HttpPut("{notaryId:int}")]
    public async Task<IActionResult> Decide(int notaryId, [FromBody] NotaryVerificationDecisionDto decision)
    {
        if (!await IsAdministratorAsync()) return Forbid();
        if (decision.RequestId == Guid.Empty) return BadRequest();
        if (decision.Approved && (!decision.DirectoryChecked || !decision.IdentityChecked))
            return BadRequest(new { message = "Vérifiez l'annuaire officiel et l'identité via les coordonnées officielles." });
        try
        {
            await _service.DecideAsync(notaryId, decision.RequestId, decision.Approved);
            _logger.LogInformation("Vérification notaire {NotaryId}: {Approved}, administrateur {AdminId}",
                notaryId, decision.Approved, User.FindFirstValue(ClaimTypes.NameIdentifier));
            return NoContent();
        }
        catch (KeyNotFoundException e) { return NotFound(new { message = e.Message }); }
        catch (DbUpdateConcurrencyException) { return Conflict(new { message = "Demande modifiée, rechargez la liste." }); }
    }
}
