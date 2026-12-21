using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Services.Email;

public sealed class EmailChangeCodeService(
    UserManager<ApplicationUser> users,
    IDataProtectionProvider protection)
{
    private const string Provider = "ImmoSphere.EmailChange";
    private const string TokenName = "ConfirmationCode";
    private const int MaxAttempts = 5;

    public async Task<string> GenerateAsync(ApplicationUser user, string email)
    {
        var previous = await GetPendingAsync(user);
        var code = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6", CultureInfo.InvariantCulture);
        while (code == previous?.Code)
        {
            code = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6", CultureInfo.InvariantCulture);
        }

        await SaveAsync(user, new PendingCode(email, code, user.SecurityStamp, DateTimeOffset.UtcNow.AddMinutes(10), 0));
        return code;
    }

    public async Task<string?> VerifyAsync(ApplicationUser user, string email, string code)
    {
        var pending = await GetPendingAsync(user);
        if (pending is null || pending.ExpiresAt <= DateTimeOffset.UtcNow ||
            pending.SecurityStamp != user.SecurityStamp || pending.Attempts >= MaxAttempts)
        {
            return null;
        }

        // Réserver la tentative avant de vérifier le code, même si plusieurs requêtes arrivent ensemble.
        await SaveAsync(user, pending with { Attempts = pending.Attempts + 1 });
        if (!string.Equals(pending.Email, email, StringComparison.OrdinalIgnoreCase) ||
            !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(pending.Code), Encoding.UTF8.GetBytes(code)))
        {
            return null;
        }

        return await users.GenerateChangeEmailTokenAsync(user, email);
    }

    private async Task<PendingCode?> GetPendingAsync(ApplicationUser user)
    {
        var value = await users.GetAuthenticationTokenAsync(user, Provider, TokenName);
        if (value is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<PendingCode>(GetProtector(user).Unprotect(value));
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private async Task SaveAsync(ApplicationUser user, PendingCode pending)
    {
        var value = GetProtector(user).Protect(JsonSerializer.Serialize(pending));
        var result = await users.SetAuthenticationTokenAsync(user, Provider, TokenName, value);
        if (result.Errors.Any(error => error.Code == "ConcurrencyFailure"))
        {
            throw new DbUpdateConcurrencyException("Une demande de confirmation a été modifiée simultanément.");
        }
        if (!result.Succeeded)
        {
            throw new InvalidOperationException("Le code de confirmation n’a pas pu être enregistré.");
        }
    }

    private IDataProtector GetProtector(ApplicationUser user) => protection.CreateProtector(Provider, user.Id);

    private sealed record PendingCode(string Email, string Code, string? SecurityStamp, DateTimeOffset ExpiresAt, int Attempts);
}
