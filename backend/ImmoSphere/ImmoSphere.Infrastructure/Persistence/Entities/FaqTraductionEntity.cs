namespace ImmoSphere.Infrastructure.Persistence.Entities;

/// <summary>
/// Traduction d'une question/réponse de la FAQ dans une langue (fr, en, de, nl).
/// Les colonnes <c>titre</c> et <c>libelle</c> de <see cref="FaqEntity"/> restent la version
/// française de repli afin de conserver les données existantes sans transformation.
/// </summary>
public class FaqTraductionEntity
{
    public int FaqId { get; set; }
    public FaqEntity Faq { get; set; } = null!;

    /// <summary>Code ISO 639-1 en minuscules : fr, en, de, nl.</summary>
    public string CodeLangue { get; set; } = string.Empty;

    public string Titre { get; set; } = string.Empty;
    public string? Libelle { get; set; }
}
