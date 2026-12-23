using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using ImmoSphere.Domain.Core;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Infrastructure.Services.Email;

public static class EmailCatalog
{
    private record Template(string Subject, string Body);

    private record Translation(
        string Signature, string Greeting, string VisitGreeting, string VisitLabel,
        string VisitFooter, string Property, string Reason, string ProposalCancelled,
        string DatePattern, Dictionary<EmailType, Template> Templates);

    private static readonly Dictionary<string, Translation> Languages = Load();
    private static readonly TimeZoneInfo Brussels = TimeZoneInfo.FindSystemTimeZoneById("Europe/Brussels");

    private static Dictionary<string, Translation> Load()
    {
        var languages = new Dictionary<string, Translation>();
        var assembly = typeof(EmailCatalog).Assembly;

        foreach (var language in SupportedLanguages.Supportees)
        {
            using var stream = assembly.GetManifestResourceStream($"ImmoSphere.Email.{language}.json")
                ?? throw new InvalidOperationException($"Le fichier des e-mails {language}.json est introuvable.");

            var translation = JsonSerializer.Deserialize<Translation>(stream)
                ?? throw new InvalidOperationException($"Le fichier des e-mails {language}.json est vide.");

            languages.Add(language, translation);

            foreach (var type in Enum.GetValues<EmailType>())
            {
                if (!translation.Templates.ContainsKey(type))
                    throw new InvalidOperationException($"E-mail manquant : {language}/{type}.");
            }
        }

        return languages;
    }

    public static string Signature(string language) => Languages[language].Signature;

    public static RenderedEmail Render(EmailMessage message, string? language)
    {
        var code = SupportedLanguages.Normaliser(language);
        var translation = Languages[code];
        var template = translation.Templates[message.Type];
        var visit = message.Visit;

        // Un seul passage : le texte d'un utilisateur ne peut pas introduire un autre paramètre.
        var body = Regex.Replace(template.Body, @"\{([a-zA-Z]+)\}", match =>
            RenderField(match.Groups[1].Value, message, translation, code));

        if (visit != null)
        {
            var label = translation.VisitLabel.Replace("{id}", visit.Id.ToString());
            var title = Encode(visit.Title ?? translation.Property);
            body = $"""
                <h2>{template.Subject}</h2>
                <p>{translation.VisitGreeting}</p>
                <p><strong>{title}</strong><br>{label}</p>
                {body}
                <p>{translation.VisitFooter}</p>
                """;
        }

        return new RenderedEmail(template.Subject, body, code);
    }

    private static string RenderField(string field, EmailMessage message, Translation translation, string language)
    {
        var visit = message.Visit;
        switch (field)
        {
            case "greeting":
                var greeting = translation.Greeting.Replace("{firstName}", Encode(message.FirstName));
                return $"<h2>{greeting}</h2>";
            case "code":
                return ImmoSphereEmailTemplate.CodeBlock(message.Code);
            case "reference":
                return message.Reference?.ToString() ?? string.Empty;
            case "name":
                return Encode(message.Name);
            case "message":
                return Encode(message.Reason);
            case "reason":
                if (string.IsNullOrWhiteSpace(message.Reason)) return string.Empty;
                return $"<p><strong>{translation.Reason}:</strong> {Encode(message.Reason)}</p>";
            case "until":
                return FormatDate(message.UntilUtc, language);
            case "start":
                return FormatDate(visit?.StartUtc, language);
            case "proposed":
                return FormatDate(visit?.ProposedUtc, language);
            case "expires":
                return FormatDate(visit?.ExpiresUtc, language);
            case "duration":
                return visit?.Duration?.ToString() ?? throw new InvalidOperationException("Durée manquante.");
            case "proposedDuration":
                return visit?.ProposedDuration?.ToString() ?? throw new InvalidOperationException("Durée proposée manquante.");
            case "cancelled":
                return visit?.ProposalCancelled == true ? $"<p>{translation.ProposalCancelled}</p>" : string.Empty;
            default:
                throw new InvalidOperationException($"Paramètre d'e-mail inconnu : {field}.");
        }
    }

    private static string Encode(string? value) =>
        WebUtility.HtmlEncode(value ?? string.Empty).ReplaceLineEndings("<br>");

    private static string FormatDate(DateTime? dateUtc, string code)
    {
        if (dateUtc == null) throw new InvalidOperationException("Date manquante dans l'e-mail.");
        var local = TimeZoneInfo.ConvertTimeFromUtc(dateUtc.Value, Brussels);
        var culture = CultureInfo.GetCultureInfo(code == "en" ? "en-GB" : $"{code}-BE");
        return local.ToString(Languages[code].DatePattern, culture);
    }
}
