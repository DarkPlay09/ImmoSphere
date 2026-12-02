namespace ImmoSphere.Api.Dtos.Biens;

public sealed record PrevisualisationBrouillonResponseDto(
    BrouillonBienDetailResponseDto Bien,
    IReadOnlyList<PhotoBrouillonResponseDto> Photos,
    IReadOnlyList<Vue360BrouillonResponseDto> Vues360,
    CompletudeBrouillonResponseDto Completude
);
