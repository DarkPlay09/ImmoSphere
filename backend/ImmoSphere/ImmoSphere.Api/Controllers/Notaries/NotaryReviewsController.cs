using System.IdentityModel.Tokens.Jwt;
using ImmoSphere.Api.Dtos.Avis;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Notaries;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Controllers.Notaries;

public sealed record CreateNotaryReviewRequestDto(int Rating, string Comment);
public sealed record NotaryReplyRequestDto(string Text);
public sealed record NotaryReviewEligibilityDto(bool CanReview, bool AlreadyReviewed);

[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
[Route("api/notaries")]
public sealed class NotaryReviewsController : ControllerBase
{
    private readonly INotaryReviewsService _service;

    public NotaryReviewsController(INotaryReviewsService service)
    {
        _service = service;
    }

    [HttpGet("{notaryId}/avis/eligibilite")]
    public Task<IActionResult> GetEligibility(string notaryId, CancellationToken cancellationToken) =>
        ExecuteAsync(async userId =>
        {
            var eligibility = await _service.GetEligibilityAsync(userId, notaryId, cancellationToken);
            return Ok(new NotaryReviewEligibilityDto(eligibility.CanReview, eligibility.AlreadyReviewed));
        });

    [HttpPost("{notaryId}/avis")]
    public Task<IActionResult> CreateReview(
        string notaryId,
        [FromBody] CreateNotaryReviewRequestDto request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async userId =>
        {
            var created = await _service.CreateReviewAsync(
                userId,
                notaryId,
                request.Rating,
                request.Comment,
                cancellationToken);
            return StatusCode(StatusCodes.Status201Created, AvisDtoMapper.ToDto(created));
        });

    [HttpPost("me/avis/{avisId:int}/reponse")]
    public Task<IActionResult> PublishReply(
        int avisId,
        [FromBody] NotaryReplyRequestDto request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async userId =>
        {
            var reply = await _service.PublishReplyAsync(userId, avisId, request.Text, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, new AvisReplyDto
            {
                Text = reply.Texte,
                PublishedAt = reply.DatePublication,
                ModifiedAt = reply.DateModification,
            });
        });

    [HttpPut("me/avis/{avisId:int}/reponse")]
    public Task<IActionResult> UpdateReply(
        int avisId,
        [FromBody] NotaryReplyRequestDto request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async userId =>
        {
            var reply = await _service.UpdateReplyAsync(userId, avisId, request.Text, cancellationToken);
            return Ok(new AvisReplyDto
            {
                Text = reply.Texte,
                PublishedAt = reply.DatePublication,
                ModifiedAt = reply.DateModification,
            });
        });

    private async Task<IActionResult> ExecuteAsync(Func<string, Task<IActionResult>> action)
    {
        string? identityUserId = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            return Unauthorized(new ApiError(ApiErrorCodes.AuthenticationRequired, "Session invalide."));
        }

        try
        {
            return await action(identityUserId);
        }
        catch (NotaryReviewException ex)
        {
            return MapError(ex);
        }
    }

    private IActionResult MapError(NotaryReviewException ex) => ex.Code switch
    {
        NotaryReviewErrorCode.NotaryNotFound => NotFound(new ApiError("NOTARY_NOT_FOUND", ex.Message)),
        NotaryReviewErrorCode.ReviewNotFound => NotFound(new ApiError(ApiErrorCodes.AvisNotFound, ex.Message)),
        NotaryReviewErrorCode.ReplyNotFound => NotFound(new ApiError(ApiErrorCodes.AvisReplyNotFound, ex.Message)),
        NotaryReviewErrorCode.NotEligible => StatusCode(StatusCodes.Status403Forbidden, new ApiError("NOTARY_REVIEW_NOT_ELIGIBLE", ex.Message)),
        NotaryReviewErrorCode.NotaryRequired => StatusCode(StatusCodes.Status403Forbidden, new ApiError("NOTARY_REQUIRED", ex.Message)),
        NotaryReviewErrorCode.AlreadyReviewed => Conflict(new ApiError("AVIS_ALREADY_EXISTS", ex.Message)),
        NotaryReviewErrorCode.AlreadyAnswered => Conflict(new ApiError(ApiErrorCodes.AvisAlreadyAnswered, ex.Message)),
        NotaryReviewErrorCode.RatingInvalid => BadRequest(new ApiError("AVIS_RATING_INVALID", ex.Message)),
        NotaryReviewErrorCode.CommentRequired => BadRequest(new ApiError("AVIS_COMMENT_REQUIRED", ex.Message)),
        NotaryReviewErrorCode.CommentTooLong => BadRequest(new ApiError("AVIS_COMMENT_TOO_LONG", ex.Message)),
        NotaryReviewErrorCode.ReplyRequired => BadRequest(new ApiError(ApiErrorCodes.AvisReplyRequired, ex.Message)),
        NotaryReviewErrorCode.ReplyTooLong => BadRequest(new ApiError("AVIS_REPLY_TOO_LONG", ex.Message)),
        _ => BadRequest(new ApiError("NOTARY_REVIEW_INVALID", ex.Message)),
    };
}
