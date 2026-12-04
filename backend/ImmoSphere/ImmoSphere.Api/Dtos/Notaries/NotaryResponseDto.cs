namespace ImmoSphere.Api.Dtos.Notaries;

public sealed record NotaryResponseDto(
    string Id,
    string FullName,
    string Province,
    IReadOnlyList<string> Languages,
    string Email);
