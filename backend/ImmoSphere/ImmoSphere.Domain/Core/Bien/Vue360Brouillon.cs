namespace ImmoSphere.Domain.Core.Bien;

public sealed record Vue360Brouillon(
    int Id,
    string Libelle,
    string Chemin,
    int Ordre,
    string TexteAlternatif);
