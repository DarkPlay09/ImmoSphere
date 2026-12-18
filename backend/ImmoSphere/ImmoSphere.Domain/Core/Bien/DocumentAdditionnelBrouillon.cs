namespace ImmoSphere.Domain.Core.Bien;

public sealed record DocumentAdditionnelBrouillon(
    int Id,
    string Nom,
    string Chemin,
    string TypeMime,
    long TailleOctets,
    int Ordre);
