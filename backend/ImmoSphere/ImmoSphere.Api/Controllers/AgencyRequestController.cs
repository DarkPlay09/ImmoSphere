using System.Security.Claims;
using ImmoSphere.Api.Dtos.Profile;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Identity;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

[ApiController]
[Authorize(Roles = RoleNames.AgentImmobilier + "," + RoleNames.AgentGestionnaire)]
[Route("api/profile/agency-request")]
public sealed class AgencyRequestController(
    IAgencyRequestService service, UserManager<ApplicationUser> users) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetStatus(CancellationToken ct)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (id == null) return Unauthorized();
        return Ok(await service.GetStatusAsync(id, ct));
    }

    [HttpPost]
    [RequestSizeLimit(16 * 1024 * 1024)]
    public async Task<IActionResult> Submit([FromForm] AgencyRequestDto dto, CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user?.Email == null) return Unauthorized();

        var bce = AgencyRequest.NormalizeBce(dto.Bce);
        if (bce == null) return BadRequest(new { field = "bce" });
        if (!dto.Accepted) return BadRequest(new { field = "accepted" });
        if (dto.Proofs.Count is < 1 or > AgencyProof.MaxCount)
            return BadRequest(new { field = "proofs" });

        var proofs = new List<AgencyProof>();
        foreach (var file in dto.Proofs)
        {
            var name = Path.GetFileName(file.FileName.Replace('\\', '/'));
            if (file.Length is 0 or > AgencyProof.MaxSize || name.Length > 255 || name.Any(char.IsControl))
                return BadRequest(new { field = "proofs" });

            using var stream = new MemoryStream((int)file.Length);
            await file.CopyToAsync(stream, ct);
            var bytes = stream.ToArray();
            var type = AgencyProof.DetectType(name, bytes);
            if (type == null) return BadRequest(new { field = "proofs" });
            proofs.Add(new(name, type, bytes));
        }

        var request = new AgencyRequest(dto.Name.Trim(), bce, dto.Street.Trim(), dto.Number.Trim(),
            dto.PostalCode, dto.City.Trim(), dto.Email, dto.Phone, proofs);
        var status = await service.SubmitAsync(user.Id, user.Email, request, ct);
        return status.EmailSent == null ? Conflict(status) : Ok(status);
    }
}
