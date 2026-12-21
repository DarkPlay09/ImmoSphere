using System.Net.Mail;
using System.Security.Claims;
using ImmoSphere.Api.Dtos.Faq;
using ImmoSphere.Domain.Exceptions.Profile;
using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Services.Email;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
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

    [HttpPost("email-change")]
    [EnableRateLimiting("changement-adresse-email")]
    public async Task<IActionResult> RequestEmailChange(
        [FromBody] RequestEmailChangeDto request,
        [FromServices] UserManager<ApplicationUser> users,
        [FromServices] EmailChangeCodeService codes,
        [FromServices] IEmailService emailService)
    {
        var user = await users.GetUserAsync(User);
        if (user is null)
        {
            return Unauthorized();
        }

        var email = request.Email?.Trim();
        if (string.IsNullOrEmpty(email) || email.Length > 256 ||
            !MailAddress.TryCreate(email, out var address) ||
            !string.Equals(address.Address, email, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { code = "EMAIL_INVALID" });
        }

        if (await users.FindByEmailAsync(email) is not null)
        {
            return Conflict(new { code = "EMAIL_UNAVAILABLE" });
        }

        string code;
        try
        {
            code = await codes.GenerateAsync(user, email);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { code = "profile_conflict" });
        }

        await emailService.SendEmailAsync(
            email,
            "Confirmez votre nouvelle adresse e-mail ImmoSphere",
            ImmoSphereEmailTemplate.EmailChangeConfirmation(code));

        return NoContent();
    }

    [HttpPut("update")]
    public async Task<IActionResult> UpdateProfile(
        [FromBody] UpdateProfileRequestDto profile,
        [FromServices] UserManager<ApplicationUser> users,
        [FromServices] EmailChangeCodeService codes)
    {
        string? userId =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        try
        {
            string? emailChangeToken = null;
            if (profile.EmailChangeCode is { } submittedCode)
            {
                var user = await users.FindByIdAsync(userId);
                if (user is null)
                {
                    return Unauthorized();
                }

                var code = submittedCode.Trim();
                if (code.Length == 6 && code.All(char.IsAsciiDigit))
                {
                    emailChangeToken = await codes.VerifyAsync(user, profile.Email.Trim(), code);
                }
                if (emailChangeToken is null)
                {
                    return BadRequest(new { code = "EMAIL_CHANGE_INVALID_TOKEN" });
                }
            }

            var updatedProfile = await _service.UpdateProfileWithProfessionalFieldsAsync(
                userId,
                profile.GivenName,
                profile.Name,
                profile.Email,
                profile.PhoneNumber,
                profile.EnterpriseNumber,
                profile.ApprovalNumber,
                emailChangeToken);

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
