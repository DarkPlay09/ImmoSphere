namespace ImmoSphere.Domain.Core.Bien;

public sealed record PlageHoraireVisite(
    DateOnly Date,
    TimeOnly HeureDebut,
    TimeOnly HeureFin,
    int DureeMinutes,
    DateTime DebutUtc,
    DateTime FinUtc
);