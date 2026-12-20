using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Core.Notaries;

namespace ImmoSphere.Domain.Services.Interfaces;

public interface INotaryReviewsService
{
    Task<NotaryReviewEligibility> GetEligibilityAsync(
        string authorIdentityUserId,
        string notaryIdentityUserId,
        CancellationToken cancellationToken = default);

    Task<AvisAgence> CreateReviewAsync(
        string authorIdentityUserId,
        string notaryIdentityUserId,
        int rating,
        string? comment,
        CancellationToken cancellationToken = default);

    Task<ReponseAvis> PublishReplyAsync(
        string notaryIdentityUserId,
        int avisId,
        string? text,
        CancellationToken cancellationToken = default);

    Task<ReponseAvis> UpdateReplyAsync(
        string notaryIdentityUserId,
        int avisId,
        string? text,
        CancellationToken cancellationToken = default);
}
