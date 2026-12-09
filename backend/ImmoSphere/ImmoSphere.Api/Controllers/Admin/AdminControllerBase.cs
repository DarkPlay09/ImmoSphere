using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Exceptions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers.Admin;

/// <summary>
/// Contrôleur de base de l'espace administrateur (<c>/api/admin/...</c>) :
/// extrait l'identifiant du jeton et traduit les erreurs métier en codes d'erreur stables (401, 403, 404, 409, 400).
/// </summary>
[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public abstract class AdminControllerBase : ControllerBase
{
    private readonly ILogger _logger;

    protected AdminControllerBase(ILogger logger)
    {
        _logger = logger;
    }

    protected async Task<IActionResult> ExecuteAdminAsync(Func<string, Task<IActionResult>> action)
    {
        string? identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            return Unauthorized(new ApiError(ApiErrorCodes.AuthenticationRequired, "Session invalide."));
        }

        try
        {
            return await action(identityUserId);
        }
        catch (AdminRequiredException ex)
        {
            _logger.LogWarning("Accès à l'espace administrateur refusé : rôle manquant.");
            return StatusCode(StatusCodes.Status403Forbidden, new ApiError(ApiErrorCodes.AdminRequired, ex.Message));
        }
        catch (AdminUserNotFoundException ex)
        {
            return NotFound(new ApiError(ApiErrorCodes.AdminUserNotFound, ex.Message));
        }
        catch (RechercheAdminInvalideException ex)
        {
            return BadRequest(new ApiError(CodeErreurRecherche(ex.Regle), ex.Message));
        }
        catch (ConflitAdminException ex)
        {
            _logger.LogInformation("Opération d'administration refusée : {Conflit}", ex.Conflit);
            return Conflict(new ApiError(CodeErreurConflit(ex.Conflit), ex.Message));
        }
    }

    private static string CodeErreurRecherche(RegleRechercheAdmin regle) => regle switch
    {
        RegleRechercheAdmin.TexteTropLong => ApiErrorCodes.SearchTooLong,
        RegleRechercheAdmin.PageInvalide => ApiErrorCodes.InvalidPage,
        _ => ApiErrorCodes.InvalidPageSize,
    };

    private static string CodeErreurConflit(ConflitAdmin conflit) => conflit switch
    {
        ConflitAdmin.DejaAdministrateur => ApiErrorCodes.AdminAlreadyExists,
        ConflitAdmin.RoleProfessionnelExistant => ApiErrorCodes.AccountAlreadyHasRole,
        ConflitAdmin.DernierAdministrateur => ApiErrorCodes.LastAdminCannotBeRemoved,
        _ => ApiErrorCodes.AdminAlreadyRevoked,
    };
}
