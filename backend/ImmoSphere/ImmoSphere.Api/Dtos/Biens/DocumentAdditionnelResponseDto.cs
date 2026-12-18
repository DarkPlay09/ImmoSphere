namespace ImmoSphere.Api.Dtos.Biens;

public sealed record DocumentAdditionnelResponseDto(
    int Id,
    string Nom,
    string Chemin,
    string TypeMime,
    long TailleOctets,
    int Ordre);
