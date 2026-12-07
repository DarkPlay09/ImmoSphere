namespace ImmoSphere.Api.Dtos.Biens;

public sealed record CouvertureInternetBienResponseDto(
    string Operateur,
    string? TypeReseau,
    string? Technologie,
    decimal? DescendantMinMbps,
    decimal? DescendantMaxMbps,
    decimal? MontantMinMbps,
    decimal? MontantMaxMbps,
    DateTimeOffset VerifieLeUtc);
