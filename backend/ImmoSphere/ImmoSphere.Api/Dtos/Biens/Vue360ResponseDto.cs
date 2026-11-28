namespace ImmoSphere.Api.Dtos.Biens;

/// <summary>Décrit une vue panoramique affichable dans la visite 360° d'un bien.</summary>
public sealed class Vue360ResponseDto
{
    public string Libelle { get; init; } = string.Empty;
    public string Url { get; init; } = string.Empty;
    public int Ordre { get; init; }
    public string TexteAlternatif { get; init; } = string.Empty;
    public double? Surface { get; init; }
}
