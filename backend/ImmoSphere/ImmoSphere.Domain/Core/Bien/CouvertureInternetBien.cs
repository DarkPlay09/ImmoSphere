namespace ImmoSphere.Domain.Core.Bien;

public sealed record CouvertureInternetBien(
    string Operateur,
    string? TypeReseau,
    string? Technologie,
    decimal? DescendantMinMbps,
    decimal? DescendantMaxMbps,
    decimal? MontantMinMbps,
    decimal? MontantMaxMbps,
    DateTimeOffset VerifieLeUtc);
