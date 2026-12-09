using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Repository;

namespace ImmoSphere.Api.Middlewares;

/// <summary>
/// Bloque toute requête authentifiée provenant d'un compte actuellement suspendu (UC 32, règle 3),
/// sauf la déconnexion (<c>/api/auth/logout</c>) afin de permettre la fermeture de session.
/// </summary>
public sealed class VerificationSuspensionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<VerificationSuspensionMiddleware> _logger;

    public VerificationSuspensionMiddleware(
        RequestDelegate next,
        ILogger<VerificationSuspensionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context,
        IVerificationSuspensionRepository suspensionRepository,
        TimeProvider timeProvider)
    {
        if (context.User.Identity?.IsAuthenticated == true
            && !context.Request.Path.Equals("/api/auth/logout", StringComparison.OrdinalIgnoreCase))
        {
            string? identityUserId = context.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!string.IsNullOrWhiteSpace(identityUserId))
            {
                var suspension = await suspensionRepository.GetActiveByIdentityUserIdAsync(
                    identityUserId,
                    timeProvider.GetUtcNow(),
                    context.RequestAborted);

                if (suspension is not null)
                {
                    _logger.LogWarning("Requête API refusée : compte utilisateur suspendu.");
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    await context.Response.WriteAsJsonAsync(new
                    {
                        code = ApiErrorCodes.AccountSuspended,
                        message = "Votre compte est actuellement suspendu.",
                        suspensionType = suspension.Type == TypeSuspension.Definitive
                            ? ReglesModerationAdmin.TypeSuspensionDefinitive
                            : ReglesModerationAdmin.TypeSuspensionTemporaire,
                        dateFinUtc = suspension.DateFinUtc,
                    }, context.RequestAborted);
                    return;
                }
            }
        }

        await _next(context);
    }
}
