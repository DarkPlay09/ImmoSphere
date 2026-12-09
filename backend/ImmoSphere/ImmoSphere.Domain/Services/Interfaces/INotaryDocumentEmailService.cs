namespace ImmoSphere.Domain.Services.Interfaces;

public interface INotaryDocumentEmailService
{
    Task SendAsync(string identityUserId, Guid caseId, string[]? documentIds, string[]? recipients,
        string? subject, string? message);
}
