namespace ImmoSphere.Domain.Core.Profil;

/// <summary>Issue d'un changement de mot de passe depuis le profil (UC26, US 26.10).</summary>
public enum ResultatChangementMotDePasse
{
    Succes,

    /// <summary>Le mot de passe actuel saisi ne correspond pas.</summary>
    MotDePasseActuelIncorrect,

    /// <summary>Le nouveau mot de passe ne respecte pas les règles (celles ci-dessous ou celles d'Identity).</summary>
    NouveauMotDePasseRefuse,

    /// <summary>Le compte de l'utilisateur connecté n'existe plus.</summary>
    UtilisateurIntrouvable,
}

/// <summary>
/// Règles affichées sous le champ « Nouveau mot de passe » : 8 caractères, une majuscule, un chiffre et un
/// caractère spécial. Identity ajoute ses propres règles (une minuscule) au moment de l'enregistrement.
/// </summary>
public static class ReglesMotDePasse
{
    public const int LongueurMinimale = 8;

    public static bool EstConforme(string? motDePasse) =>
        motDePasse is { Length: >= LongueurMinimale }
        && motDePasse.Any(char.IsUpper)
        && motDePasse.Any(char.IsDigit)
        && motDePasse.Any(c => !char.IsLetterOrDigit(c));
}
