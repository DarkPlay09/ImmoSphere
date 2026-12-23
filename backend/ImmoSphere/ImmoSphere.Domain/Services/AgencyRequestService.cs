using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace ImmoSphere.Domain.Services;

public sealed class AgencyRequestService(
    IAgencyRequestRepository repository,
    IEmailService email,
    ILogger<AgencyRequestService> logger) : IAgencyRequestService
{
    public Task<AgencyRequestStatus> GetStatusAsync(string userId, CancellationToken ct) =>
        repository.GetStatusAsync(userId, ct);

    public async Task<AgencyRequestStatus> SubmitAsync(
        string userId, string accountEmail, AgencyRequest request, CancellationToken ct)
    {
        var result = await repository.SubmitAsync(userId, request, ct);
        if (result.EmailSent is null) return result;

        try
        {
            await email.SendEmailAsync(accountEmail, new EmailMessage(EmailType.AgencyRequest)
            {
                AccountId = userId,
                Reference = result.Reference
            });
            return result with { EmailSent = true };
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Échec de l’accusé de réception de la demande {Reference}", result.Reference);
            return result;
        }
    }
}
