namespace ImmoSphere.Domain.Services.Interfaces;

public record EmailAttachment(string Name, byte[] Content, string MimeType);

public interface IEmailWithAttachmentsService
{
    Task SendEmailWithAttachmentsAsync(IReadOnlyList<string> recipients, string subject, string body,
        IReadOnlyList<EmailAttachment> attachments);
}
