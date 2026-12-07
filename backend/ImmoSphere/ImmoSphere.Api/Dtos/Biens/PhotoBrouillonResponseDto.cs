namespace ImmoSphere.Api.Dtos.Biens;

public sealed record PhotoBrouillonResponseDto(
    int Id,
    string Chemin,
    int Ordre,
    string TexteAlternatif,
    bool EstRetoucheeParIa = false
);
