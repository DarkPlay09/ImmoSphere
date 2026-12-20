namespace ImmoSphere.Domain.Core.Notaries;

public sealed record NotaryReviewEligibility(bool CanReview, bool AlreadyReviewed);

public enum NotaryReviewErrorCode
{
    NotaryNotFound,
    NotEligible,
    AlreadyReviewed,
    RatingInvalid,
    CommentRequired,
    CommentTooLong,
    NotaryRequired,
    ReviewNotFound,
    ReplyRequired,
    ReplyTooLong,
    AlreadyAnswered,
    ReplyNotFound,
}

public sealed class NotaryReviewException(NotaryReviewErrorCode code, string message) : Exception(message)
{
    public NotaryReviewErrorCode Code { get; } = code;
}
