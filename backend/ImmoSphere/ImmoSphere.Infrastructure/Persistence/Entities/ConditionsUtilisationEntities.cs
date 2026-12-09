namespace ImmoSphere.Infrastructure.Persistence.Entities;

/// <summary>
/// Version des conditions d'utilisation (UC 36). Une version sans date de publication est le brouillon
/// de l'administrateur ; la version publiée la plus récente est celle affichée au public.
/// </summary>
public class VersionConditionsUtilisationEntity
{
    public int Id { get; set; }
    public DateTime DateCreationUtc { get; set; }
    public DateTime DateModificationUtc { get; set; }
    public DateTime? DatePublicationUtc { get; set; }
    public int? AuteurId { get; set; }
    public UtilisateurEntity? Auteur { get; set; }
    public int? PublieParId { get; set; }
    public UtilisateurEntity? PubliePar { get; set; }
    public ICollection<TraductionConditionsUtilisationEntity> Traductions { get; set; } =
        new List<TraductionConditionsUtilisationEntity>();
}

/// <summary>Texte d'une version des conditions d'utilisation dans une langue (fr, en, de, nl).</summary>
public class TraductionConditionsUtilisationEntity
{
    public int VersionId { get; set; }
    public VersionConditionsUtilisationEntity Version { get; set; } = null!;
    public string CodeLangue { get; set; } = string.Empty;
    public string Contenu { get; set; } = string.Empty;
}
