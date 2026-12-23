using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[Route("api/language")]
public class LanguageController : ControllerBase
{
    private readonly ILanguageService languageService;

    public LanguageController(ILanguageService languageService)
    {
        this.languageService = languageService;
    }

    [HttpPatch]
    public async Task<IActionResult> Update([FromQuery] string lang, CancellationToken cancellationToken)
    {
        // Récupère l'utilisateur courant
        var userId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

        var result = await languageService.UpdateLanguageAsync(userId, lang, cancellationToken);

        if (result == LanguageUpdateResult.Updated)
        {
            return NoContent();
        }

        if (result == LanguageUpdateResult.InvalidLanguage)
        {
            return BadRequest(new { field = "lang" });
        }

        if (result == LanguageUpdateResult.UserNotFound)
        {
            return NotFound();
        }

        throw new InvalidOperationException();
    }
}