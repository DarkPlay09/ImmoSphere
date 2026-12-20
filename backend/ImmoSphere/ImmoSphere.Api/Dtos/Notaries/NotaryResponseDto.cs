using System.Text.Json.Serialization;
using ImmoSphere.Api.Dtos.Avis;

namespace ImmoSphere.Api.Dtos.Notaries;

public sealed record NotaryResponseDto(
    string Id,
    string FullName,
    string Province,
    IReadOnlyList<string> Languages,
    string Email,
    string? Street,
    string? Number,
    string? Box,
    string? PostalCode,
    string? City,
    string? Description,
    bool IsIdentityVerified = false,
    bool IsBceValidated = false,
    bool IsVerified = false,
    string? Phone = null,
    string? ImageUrl = null,
    string? BceNumber = null)
{
    // Ces propriétés ne sont renseignées que pour le détail du notaire.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public NotaryReviewSummaryDto? ReviewSummary { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AvisDto>? Reviews { get; init; }
}

public sealed record NotaryReviewSummaryDto(
    double? AverageRating,
    int ReviewCount,
    IReadOnlyList<RatingCountDto> RatingDistribution);
