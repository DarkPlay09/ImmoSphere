namespace ImmoSphere.Domain.Core.Avis;

/// <summary>Nombre d'avis ayant reçu une note donnée.</summary>
public record RepartitionNote(int Note, int Nombre)
{
    public const int NoteMin = 1;
    public const int NoteMax = 5;
}
