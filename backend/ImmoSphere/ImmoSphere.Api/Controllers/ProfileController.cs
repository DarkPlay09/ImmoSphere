using System.Security.Claims;
using ImmoSphere.Api.Dtos.Faq;
using ImmoSphere.Domain.Exceptions.Profile;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/profile")]
public class ProfileController  : ControllerBase
{

    private readonly ILogger<ProfileController> _logger;
    private readonly IUpdateProfileService _service;

    public ProfileController(ILogger<ProfileController> logger, IUpdateProfileService service)
    {
        _logger = logger;
        _service = service;
    }

    [HttpPut("update")]
    public async Task<IActionResult> UpdateProfile(
        [FromBody] UpdateProfileRequestDto profile)
    {
        string? userId =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        try
        {
            var updatedProfile = await _service.UpdateProfileWithProfessionalFieldsAsync(
                userId,
                profile.GivenName,
                profile.Name,
                profile.Email,
                profile.PhoneNumber,
                profile.EnterpriseNumber,
                profile.ApprovalNumber);

            _logger.LogInformation(
                "Profil utilisateur modifié avec succès.");

            return Ok(new
            {
                id = updatedProfile.Id,
                givenName = updatedProfile.GivenName,
                name = updatedProfile.Name,
                email = updatedProfile.Email,
                phoneNumber = updatedProfile.PhoneNumber,
                enterpriseNumber = updatedProfile.EnterpriseNumber,
                approvalNumber = updatedProfile.ApprovalNumber
            });
        }
        catch (InvalidInformationsExeption ex)
        {
            return BadRequest(new { code = ex.Code ?? "INVALID_PROFILE", message = ex.Message });
        }
        catch (UnavailableEmailException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { message = "Le profil a été modifié. Rechargez la page.", code = "profile_conflict" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}