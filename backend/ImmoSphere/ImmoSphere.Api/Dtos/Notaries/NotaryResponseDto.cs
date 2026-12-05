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
    bool IsVerified = false);
