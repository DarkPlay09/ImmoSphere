using System.Net.Mail;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

public class NotaryDocumentEmailService(INotaryCaseService cases, IEmailWithAttachmentsService email)
    : INotaryDocumentEmailService
{
    private const long MaximumAttachmentBytes = 10 * 1024 * 1024;

    public async Task SendAsync(string identityUserId, Guid caseId, string[]? documentIds, string[]? recipients,
        string? subject, string? message)
    {
        if (documentIds is null || documentIds.Length == 0 || documentIds.Length > 20 ||
            documentIds.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Sélectionnez au moins un document (maximum 20).");
        if (recipients is null || recipients.Length == 0 || recipients.Length > 3)
            throw new ArgumentException("Sélectionnez au moins un destinataire.");
        if (string.IsNullOrWhiteSpace(subject) || subject.Length > 200 || subject.Any(char.IsControl))
            throw new ArgumentException("L'objet est obligatoire et limité à 200 caractères.");
        if (string.IsNullOrWhiteSpace(message) || message.Length > 10000 || message.Contains('\0'))
            throw new ArgumentException("Le message est obligatoire et limité à 10000 caractères.");

        // Réutilise les contrôles UC29 : rôle, vérification et association acceptée.
        var dossier = await cases.GetCaseAsync(identityUserId, caseId);
        var addresses = new List<string>();
        foreach (var recipient in recipients.Distinct())
        {
            var address = recipient switch
            {
                "client" => dossier.Client.Email,
                "owner" => dossier.Owner?.Email,
                "agency" => dossier.Agency?.Email,
                _ => null
            };
            if (string.IsNullOrWhiteSpace(address) || address.Any(char.IsControl) ||
                !MailAddress.TryCreate(address, out var mailbox) ||
                !string.Equals(mailbox.Address, address, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Un destinataire sélectionné est indisponible ou invalide.");
            addresses.Add(mailbox.Address);
        }

        var attachments = new List<EmailAttachment>();
        long totalBytes = 0;
        foreach (var documentId in documentIds.Distinct())
        {
            var document = dossier.Documents.SingleOrDefault(d => d.Id == documentId)
                ?? throw new KeyNotFoundException("Document introuvable.");
            // Le repository vérifie à nouveau que le document appartient au dossier accessible.
            var file = await cases.GetDocumentAsync(identityUserId, caseId, documentId);
            totalBytes += file.Content.LongLength;
            if (totalBytes > MaximumAttachmentBytes)
                throw new ArgumentException("Les pièces jointes dépassent 10 Mo au total.");
            attachments.Add(new EmailAttachment(file.Name, file.Content, document.MimeType));
        }

        await email.SendEmailWithAttachmentsAsync(addresses.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            subject.Trim(), message.Trim(), attachments);
    }
}
