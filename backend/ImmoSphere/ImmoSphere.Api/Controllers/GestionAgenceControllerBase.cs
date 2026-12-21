using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Exceptions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers;

/// <summary>
/// Base des contrôleurs de l'espace de gestion de l'agence (UC26) : retrouve l'utilisateur du jeton
/// et traduit les refus métier en codes d'erreur stables (401, 403, 404 et 400).
/// </summary>
[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public abstract class GestionAgenceControllerBase : ControllerBase
{
    private readonly ILogger _logger;

    protected GestionAgenceControllerBase(ILogger logger)
    {
        _logger = logger;
    }

    protected async Task<IActionResult> ExecuteAsync(Func<string, Task<IActionResult>> action)
    {
        string? identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            return Unauthorized(new ApiError(ApiErrorCodes.AuthenticationRequired, "Session invalide."));
        }

        try
        {
            return await action(identityUserId);
        }
        catch (AgenceManagerRequiredException ex)
        {
            _logger.LogWarning("Accès à l'espace de gestion refusé : utilisateur non gestionnaire");
            return StatusCode(StatusCodes.Status403Forbidden, new ApiError(ApiErrorCodes.AgenceManagerRequired, ex.Message));
        }
        catch (Exception ex) when (ex is AgenceNonRattacheeException or AgenceNotFoundException)
        {
            _logger.LogWarning("Agence du gestionnaire introuvable");
            return NotFound(new ApiError(ApiErrorCodes.AgenceNotFound, ex.Message));
        }
        catch (ProfilAgenceInvalideException ex)
        {
            _logger.LogInformation("Saisie refusée dans l'espace de gestion : {Regle}", ex.Regle);
            return BadRequest(new ApiError(CodeErreur(ex.Regle), ex.Message));
        }
    }

    private static string CodeErreur(RegleProfilAgence regle) => regle switch
    {
        RegleProfilAgence.NomRequis => ApiErrorCodes.AgenceNameRequired,
        RegleProfilAgence.NomTropLong => ApiErrorCodes.AgenceNameTooLong,
        RegleProfilAgence.TexteTropLong => ApiErrorCodes.AgenceTextTooLong,
        RegleProfilAgence.DescriptionTropLongue => ApiErrorCodes.AgenceDescriptionTooLong,
        RegleProfilAgence.CodePostalInvalide => ApiErrorCodes.AgencePostalCodeInvalid,
        RegleProfilAgence.TelephoneInvalide => ApiErrorCodes.AgencePhoneInvalid,
        RegleProfilAgence.EmailInvalide => ApiErrorCodes.AgenceEmailInvalid,
        RegleProfilAgence.SiteWebInvalide => ApiErrorCodes.AgenceWebsiteInvalid,
        RegleProfilAgence.AnneeFondationInvalide => ApiErrorCodes.AgenceFoundedYearInvalid,
        RegleProfilAgence.ListeTropLongue => ApiErrorCodes.AgenceListTooLong,
        RegleProfilAgence.TropDeServices => ApiErrorCodes.AgenceServicesLimitExceeded,
        RegleProfilAgence.LogoInvalide => ApiErrorCodes.AgenceLogoInvalid,
        RegleProfilAgence.LogoTropVolumineux => ApiErrorCodes.AgenceLogoTooLarge,
        _ => ApiErrorCodes.AgenceValueUnknown,
    };
}
