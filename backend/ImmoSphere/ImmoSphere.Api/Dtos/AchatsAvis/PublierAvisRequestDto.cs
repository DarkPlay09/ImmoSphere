namespace ImmoSphere.Api.Dtos.AchatsAvis;

/// <summary>
/// Corps de <c>POST /api/ventes/{venteId}/avis</c>. Les deux champs sont facultatifs ici :
/// le service les valide et renvoie un code d'erreur stable s'ils manquent.
/// </summary>
public class PublierAvisRequestDto
{
    public int? Rating { get; init; }

    public string? Comment { get; init; }
}
