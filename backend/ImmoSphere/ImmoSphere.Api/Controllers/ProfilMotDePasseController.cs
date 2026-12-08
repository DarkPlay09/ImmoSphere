using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Api.Dtos.Profile;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Profil;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Changement du mot de passe du compte connecté, en confirmant le mot de passe actuel (UC26, US 26.10).
/// Complète le profil de l'UC 15 (<c>/api/profile/update</c>) sans le modifier.
/// </summary>
[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[Route("api/profile/password")]
public class ProfilMotDePasseController : ControllerBase
{
    private readonly IChangementMotDePasseService _service;
    private readonly ILogger<ProfilMotDePasseController> _logger;

    public ProfilMotDePasseController(IChangementMotDePasseService service, ILogger<ProfilMotDePasseController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpPost]
    [EnableRateLimiting("changement-mot-de-passe")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiError>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiError>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequestDto request)
    {
        string? identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            return Unauthorized(new ApiError(ApiErrorCodes.AuthenticationRequired, "Session invalide."));
        }

        var resultat = await _service.ChangerAsync(identityUserId, request.CurrentPassword, request.NewPassword);
        _logger.LogInformation("Changement de mot de passe depuis le profil : {Resultat}", resultat);

        return resultat switch
        {
            ResultatChangementMotDePasse.Succes => NoContent(),
            ResultatChangementMotDePasse.MotDePasseActuelIncorrect => BadRequest(
                new ApiError(ApiErrorCodes.CurrentPasswordIncorrect, "Le mot de passe actuel est incorrect.")),
            ResultatChangementMotDePasse.NouveauMotDePasseRefuse => BadRequest(
                new ApiError(ApiErrorCodes.PasswordTooWeak, "Le nouveau mot de passe ne respecte pas les règles.")),
            _ => Unauthorized(new ApiError(ApiErrorCodes.AuthenticationRequired, "Session invalide.")),
        };
    }
}
