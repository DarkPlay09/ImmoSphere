namespace ImmoSphere.Domain.Core.Bien;

public sealed record ResultatCompletudeBrouillon(
    IReadOnlyList<string> ChampsManquants)
{
    public bool EstComplet => ChampsManquants.Count == 0;
}
