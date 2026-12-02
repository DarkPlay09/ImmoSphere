namespace ImmoSphere.Api.Dtos.Biens;

public sealed record PrevisualisationBrouillonResponseDto(
    BrouillonBienDetailResponseDto Bien,
    IReadOnlyList<PhotoBrouillonResponseDto> Photos,
    CompletudeBrouillonResponseDto Completude
);
