namespace ImmoSphere.Domain.Core.Bien;

/// <summary>Représente une vue panoramique d'une pièce d'un bien.</summary>
public sealed record Vue360Bien(
    string Libelle,
    string Chemin,
    int Ordre,
    string TexteAlternatif,
    double? Surface
);
