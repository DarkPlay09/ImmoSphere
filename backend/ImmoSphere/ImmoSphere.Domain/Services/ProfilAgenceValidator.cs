using System.Net.Mail;
using System.Text.RegularExpressions;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using static ImmoSphere.Domain.Core.Agence.ReferentielGestionAgence;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Nettoie (espaces, doublons, champs vides) puis valide le profil saisi par l'agent gestionnaire.
/// Lève <see cref="ProfilAgenceInvalideException"/> à la première règle non respectée.
/// </summary>
public static partial class ProfilAgenceValidator
{
    public static ModificationProfilAgence Normaliser(ModificationProfilAgence saisie, int anneeCourante)
    {
        ArgumentNullException.ThrowIfNull(saisie);

        var profil = new ModificationProfilAgence
        {
            Nom = saisie.Nom?.Trim() ?? string.Empty,
            FormeJuridique = Nettoyer(saisie.FormeJuridique),
            AnneeFondation = saisie.AnneeFondation,
            RueEtNumero = Nettoyer(saisie.RueEtNumero),
            CodePostal = Nettoyer(saisie.CodePostal),
            Localite = Nettoyer(saisie.Localite),
            Region = Nettoyer(saisie.Region),
            Telephone = Nettoyer(saisie.Telephone),
            Mail = Nettoyer(saisie.Mail),
            SiteWeb = Nettoyer(saisie.SiteWeb),
            Horaires = Nettoyer(saisie.Horaires),
            Description = RichTextSanitizer.Sanitize(saisie.Description, allowColors: false),
            Perimetres = NettoyerListe(saisie.Perimetres),
            Typologies = NettoyerListe(saisie.Typologies),
            Langues = NettoyerListe(saisie.Langues),
            Services = NettoyerListe(saisie.Services),
        };

        ValiderIdentite(profil, anneeCourante);
        ValiderCoordonnees(profil);
        ValiderPresentation(profil);
        return profil;
    }

    private static void ValiderIdentite(ModificationProfilAgence profil, int anneeCourante)
    {
        Exiger(profil.Nom.Length > 0, RegleProfilAgence.NomRequis, "Le nom de l'agence est obligatoire.");
        Exiger(profil.Nom.Length <= LongueurMaxNom, RegleProfilAgence.NomTropLong, "Le nom de l'agence est trop long.");
        ExigerCode(profil.FormeJuridique, FormesJuridiques);
        // Champ facultatif : la plausibilité n'est vérifiée que si une année est renseignée.
        Exiger(profil.AnneeFondation is not { } annee || (annee >= AnneeFondationMin && annee <= anneeCourante),
            RegleProfilAgence.AnneeFondationInvalide, "L'année de fondation n'est pas plausible.");
    }

    private static void ValiderCoordonnees(ModificationProfilAgence profil)
    {
        foreach (var texte in new[] { profil.RueEtNumero, profil.Localite, profil.Horaires })
        {
            Exiger((texte?.Length ?? 0) <= LongueurMaxTexte, RegleProfilAgence.TexteTropLong, "Un champ texte est trop long.");
        }

        Exiger(profil.CodePostal is null || CodePostalBelge().IsMatch(profil.CodePostal),
            RegleProfilAgence.CodePostalInvalide, "Le code postal doit compter 4 chiffres.");
        ExigerCode(profil.Region, Regions);
        Exiger(profil.Telephone is null || TelephoneValide(profil.Telephone),
            RegleProfilAgence.TelephoneInvalide, "Le numéro de téléphone est invalide.");
        Exiger(profil.Mail is null || EmailValide(profil.Mail),
            RegleProfilAgence.EmailInvalide, "L'adresse e-mail est invalide.");
        Exiger(profil.SiteWeb is null || SiteWebValide(profil.SiteWeb),
            RegleProfilAgence.SiteWebInvalide, "L'adresse du site web est invalide.");
    }

    private static void ValiderPresentation(ModificationProfilAgence profil)
    {
        Exiger((profil.Description?.Length ?? 0) <= LongueurMaxDescription,
            RegleProfilAgence.DescriptionTropLongue, "La description est trop longue.");
        Exiger(profil.Perimetres.Count <= NombreMaxPerimetres, RegleProfilAgence.ListeTropLongue, "Trop de périmètres.");
        Exiger(profil.Perimetres.All(p => p.Length <= LongueurMaxPerimetre),
            RegleProfilAgence.TexteTropLong, "Un périmètre est trop long.");
        Exiger(profil.Services.Count <= NombreMaxServices, RegleProfilAgence.TropDeServices,
            $"Une agence peut sélectionner {NombreMaxServices} services au maximum.");

        foreach (var (valeurs, referentiel) in new[]
                 {
                     (profil.Typologies, Typologies), (profil.Langues, Langues), (profil.Services, ReferentielGestionAgence.Services),
                 })
        {
            foreach (var valeur in valeurs)
            {
                ExigerCode(valeur, referentiel);
            }
        }
    }

    private static bool TelephoneValide(string telephone) =>
        TelephoneNormalise().IsMatch(SeparateursTelephone().Replace(telephone, string.Empty));

    private static bool EmailValide(string mail) =>
        mail.Length <= LongueurMaxTexte && MailAddress.TryCreate(mail, out var adresse) && adresse.Address == mail;

    private static bool SiteWebValide(string site) =>
        site.Length <= LongueurMaxTexte
        && Uri.TryCreate(site, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
        && uri.Host.Contains('.');

    private static void ExigerCode(string? code, IReadOnlySet<string> referentiel) =>
        Exiger(code is null || referentiel.Contains(code), RegleProfilAgence.ValeurInconnue,
            $"La valeur « {code} » n'est pas reconnue.");

    private static void Exiger(bool condition, RegleProfilAgence regle, string message)
    {
        if (!condition)
        {
            throw new ProfilAgenceInvalideException(regle, message);
        }
    }

    private static string? Nettoyer(string? valeur) => string.IsNullOrWhiteSpace(valeur) ? null : valeur.Trim();

    private static IReadOnlyList<string> NettoyerListe(IReadOnlyList<string>? valeurs) =>
        (valeurs ?? [])
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(v => v.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    [GeneratedRegex(@"^[0-9]{4}$")]
    private static partial Regex CodePostalBelge();

    // Même format que le téléphone du profil utilisateur (UpdateProfileService).
    [GeneratedRegex(@"^\+?[0-9]{8,15}$")]
    private static partial Regex TelephoneNormalise();

    [GeneratedRegex(@"[\s.\-/()]")]
    private static partial Regex SeparateursTelephone();
}
