namespace ImmoSphere.Api.Dtos.RendezVous;

public sealed record CreneauVisiteResponseDto(
    int Id,
    DateOnly Date,
    TimeOnly Heure,
    int DureeMinutes
);