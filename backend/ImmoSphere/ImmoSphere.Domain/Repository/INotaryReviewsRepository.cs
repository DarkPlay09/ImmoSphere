using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Core.Notaries;

namespace ImmoSphere.Domain.Repository;

public interface INotaryReviewsRepository
{
    Task<NotaryReviewEligibility> GetEligibilityAsync(
        string authorIdentityUserId,
        string notaryIdentityUserId,
        CancellationToken cancellationToken = default);

    Task<AvisAgence> CreateReviewAsync(
        string authorIdentityUserId,
        string notaryIdentityUserId,
        int rating,
        string comment,
        DateTime nowUtc,
        CancellationToken cancellationToken = default);

    Task<ReponseAvis> PublishReplyAsync(
        string notaryIdentityUserId,
        int avisId,
        string text,
        DateTime nowUtc,
        CancellationToken cancellationToken = default);

    Task<ReponseAvis> UpdateReplyAsync(
        string notaryIdentityUserId,
        int avisId,
        string text,
        DateTime nowUtc,
        CancellationToken cancellationToken = default);
}
