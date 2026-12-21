using System.Net;
using ImmoSphere.Domain.Services.Interfaces;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;

namespace ImmoSphere.Infrastructure.Services.Email;

public class SmtpEmailService : IEmailService, IEmailWithAttachmentsService
{
    private readonly IConfiguration _configuration;

    public SmtpEmailService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task SendEmailAsync(
        string to,
        string subject,
        string body)
    {
        var message = new MimeMessage();
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        message.Body = ImmoSphereEmailTemplate.CreateBody(body).ToMessageBody();
        await SendAsync(message);
    }

    public async Task SendEmailWithAttachmentsAsync(IReadOnlyList<string> recipients, string subject, string body,
        IReadOnlyList<EmailAttachment> attachments)
    {
        var message = new MimeMessage { Subject = subject };
        // Les destinataires ne voient pas les adresses des autres parties.
        foreach (var recipient in recipients)
            message.Bcc.Add(MailboxAddress.Parse(recipient));
        var html = $"<p>{WebUtility.HtmlEncode(body).ReplaceLineEndings("<br>")}</p>";
        var builder = ImmoSphereEmailTemplate.CreateBody(html, body);
        foreach (var attachment in attachments)
            builder.Attachments.Add(attachment.Name, attachment.Content, ContentType.Parse(attachment.MimeType));
        message.Body = builder.ToMessageBody();
        await SendAsync(message);
    }

    private async Task SendAsync(MimeMessage message)
    {
        var host = _configuration["Smtp:Host"]
            ?? throw new InvalidOperationException(
                "Hôte SMTP non configuré.");

        var port = _configuration.GetValue<int>("Smtp:Port");
        var enableSsl = _configuration.GetValue<bool>("Smtp:EnableSsl");

        var username = _configuration["Smtp:Username"];
        var password = _configuration["Smtp:Password"];

        var from = _configuration["Smtp:From"]
            ?? "noreply@immosphere.local";

        var fromName = _configuration["Smtp:FromName"]
            ?? "ImmoSphere";

        if (string.IsNullOrWhiteSpace(username) !=
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "L'authentification SMTP est incomplète.");
        }

        message.From.Add(new MailboxAddress(fromName, from));

        using var smtpClient = new SmtpClient
        {
            Timeout = 10_000
        };

        await smtpClient.ConnectAsync(
            host,
            port,
            enableSsl
                ? SecureSocketOptions.StartTls
                : SecureSocketOptions.None);

        if (!string.IsNullOrWhiteSpace(username) &&
            !string.IsNullOrWhiteSpace(password))
        {
            // Authentification explicite AUTH LOGIN pour Brevo.
            await smtpClient.AuthenticateAsync(
                new SaslMechanismLogin(username, password));
        }

        await smtpClient.SendAsync(message);

        await smtpClient.DisconnectAsync(true);
    }
}
