using ImmoSphere.Domain.Core;
using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Services.Email;

public class LocalizedEmailService : IEmailService, IEmailWithAttachmentsService
{
    private readonly ApplicationDbContext _db;
    private readonly ILookupNormalizer _normalizer;
    private readonly IEmailTransport _transport;

    public LocalizedEmailService(ApplicationDbContext db, ILookupNormalizer normalizer, IEmailTransport transport)
    {
        _db = db;
        _normalizer = normalizer;
        _transport = transport;
    }

    public async Task SendEmailAsync(string to, EmailMessage message)
    {
        var language = string.IsNullOrWhiteSpace(message.Language)
            ? await GetRecipientLanguageAsync(to, message.AccountId)
            : message.Language;
        var email = EmailCatalog.Render(message, language);
        await _transport.SendAsync(to, email);
    }

    public async Task SendEmailWithAttachmentsAsync(IReadOnlyList<string> recipients, string subject,
        string body, IReadOnlyList<EmailAttachment> attachments)
    {
        // Le notaire rédige le texte. Seule la signature automatique dépend du destinataire.
        var groups = new Dictionary<string, List<string>>();
        foreach (var address in recipients)
        {
            var preference = await GetRecipientLanguageAsync(address, null);
            var language = SupportedLanguages.NormalizePreference(preference) ?? SupportedLanguages.ParDefaut;
            if (!groups.ContainsKey(language))
                groups[language] = [];

            groups[language].Add(address);
        }

        foreach (var (language, addresses) in groups)
        {
            await _transport.SendWithAttachmentsAsync(addresses, subject, body, attachments, language);
        }
    }

    private Task<string?> GetRecipientLanguageAsync(string email, string? accountId)
    {
        var profiles = _db.Utilisateurs.AsNoTracking();

        // Une nouvelle adresse à confirmer n'est pas encore associée au compte.
        if (accountId != null)
        {
            profiles = profiles.Where(user => user.IdentityUserId == accountId);
        }
        else
        {
            var normalizedEmail = _normalizer.NormalizeEmail(email.Trim());
            profiles = profiles.Where(user => user.IdentityUser.NormalizedEmail == normalizedEmail);
        }

        return profiles.Select(user => user.LanguePreferee).FirstOrDefaultAsync();
    }
}

public interface IEmailTransport
{
    Task SendAsync(string to, RenderedEmail email);
    Task SendWithAttachmentsAsync(IReadOnlyList<string> recipients, string subject, string body,
        IReadOnlyList<EmailAttachment> attachments, string language);
}

public record RenderedEmail(string Subject, string Html, string Language);
