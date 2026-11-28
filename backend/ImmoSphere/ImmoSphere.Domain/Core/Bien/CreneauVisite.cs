namespace ImmoSphere.Domain.Core.Bien;

public sealed record CreneauVisite(
    int Id,
    DateOnly Date,
    TimeOnly Heure,
    int DureeMinutes);