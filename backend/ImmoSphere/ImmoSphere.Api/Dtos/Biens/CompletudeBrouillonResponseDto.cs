namespace ImmoSphere.Api.Dtos.Biens;

public sealed record CompletudeBrouillonResponseDto(
    bool EstComplet,
    IReadOnlyList<string> ChampsManquants
);
