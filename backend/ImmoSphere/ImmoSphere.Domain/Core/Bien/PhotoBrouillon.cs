namespace ImmoSphere.Domain.Core.Bien;

public sealed record PhotoBrouillon(
    int Id,
    string Chemin,
    int Ordre,
    string TexteAlternatif,
    bool EstRetoucheeParIa = false
);
