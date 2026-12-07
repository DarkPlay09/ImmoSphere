namespace ImmoSphere.Api.Dtos.Biens;

public sealed record CouvertureInternetBrouillonResponseDto(
    IReadOnlyList<ReseauInternetResponseDto> Reseaux
);

public sealed record ReseauInternetResponseDto(
    string Operateur,
    string? TypeReseau,
    string? Technologie,
    string? DebitDescendant,
    string? DebitMontant
);
