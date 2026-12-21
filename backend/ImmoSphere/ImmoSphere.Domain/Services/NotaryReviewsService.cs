using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Avis et réponses sur les notaires (M4.2 / D2) : mêmes règles de note (1..5), commentaire (max 1000),
/// réponse officielle (max 2000) et éligibilité que les avis d'agence et de biens.
/// </summary>
public sealed class NotaryReviewsService : INotaryReviewsService
{
    private const int CommentMaxLength = 1000;

    private readonly INotaryReviewsRepository _repository;
    private readonly TimeProvider _timeProvider;

    public NotaryReviewsService(INotaryReviewsRepository repository, TimeProvider? timeProvider = null)
    {
        _repository = repository;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public Task<NotaryReviewEligibility> GetEligibilityAsync(
        string authorIdentityUserId,
        string notaryIdentityUserId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(notaryIdentityUserId))
        {
            throw new NotaryReviewException(NotaryReviewErrorCode.NotaryNotFound, "Notaire introuvable.");
        }

        return _repository.GetEligibilityAsync(authorIdentityUserId, notaryIdentityUserId.Trim(), cancellationToken);
    }

    public Task<AvisAgence> CreateReviewAsync(
        string authorIdentityUserId,
        string notaryIdentityUserId,
        int rating,
        string? comment,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(notaryIdentityUserId))
        {
            throw new NotaryReviewException(NotaryReviewErrorCode.NotaryNotFound, "Notaire introuvable.");
        }

        if (rating < RepartitionNote.NoteMin || rating > RepartitionNote.NoteMax)
        {
            throw new NotaryReviewException(NotaryReviewErrorCode.RatingInvalid, "La note doit être comprise entre 1 et 5.");
        }

        string cleaned = comment?.Trim() ?? string.Empty;
        if (cleaned.Length == 0)
        {
            throw new NotaryReviewException(NotaryReviewErrorCode.CommentRequired, "Le commentaire est obligatoire.");
        }

        if (cleaned.Length > CommentMaxLength)
        {
            throw new NotaryReviewException(NotaryReviewErrorCode.CommentTooLong, "Le commentaire est trop long.");
        }

        return _repository.CreateReviewAsync(
            authorIdentityUserId,
            notaryIdentityUserId.Trim(),
            rating,
            cleaned,
            _timeProvider.GetUtcNow().UtcDateTime,
            cancellationToken);
    }

    public Task<ReponseAvis> PublishReplyAsync(
        string notaryIdentityUserId,
        int avisId,
        string? text,
        CancellationToken cancellationToken = default)
    {
        string cleaned = ValidateReply(avisId, text);
        return _repository.PublishReplyAsync(
            notaryIdentityUserId,
            avisId,
            cleaned,
            _timeProvider.GetUtcNow().UtcDateTime,
            cancellationToken);
    }

    public Task<ReponseAvis> UpdateReplyAsync(
        string notaryIdentityUserId,
        int avisId,
        string? text,
        CancellationToken cancellationToken = default)
    {
        string cleaned = ValidateReply(avisId, text);
        return _repository.UpdateReplyAsync(
            notaryIdentityUserId,
            avisId,
            cleaned,
            _timeProvider.GetUtcNow().UtcDateTime,
            cancellationToken);
    }

    private static string ValidateReply(int avisId, string? text)
    {
        if (avisId <= 0)
        {
            throw new NotaryReviewException(NotaryReviewErrorCode.ReviewNotFound, "Avis introuvable.");
        }

        string cleaned = text?.Trim() ?? string.Empty;
        if (cleaned.Length == 0)
        {
            throw new NotaryReviewException(NotaryReviewErrorCode.ReplyRequired, "La réponse est obligatoire.");
        }

        if (cleaned.Length > ReferentielAvisGestion.LongueurMaxReponse)
        {
            throw new NotaryReviewException(NotaryReviewErrorCode.ReplyTooLong, "La réponse est trop longue.");
        }

        return cleaned;
    }
}
