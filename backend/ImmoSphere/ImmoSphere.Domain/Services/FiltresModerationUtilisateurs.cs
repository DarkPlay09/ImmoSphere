using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Exceptions;

namespace ImmoSphere.Domain.Services;

/// <summary>Conversion des paramètres de requête de la liste des utilisateurs (UC 32) en critères typés.</summary>
internal static class FiltresModerationUtilisateurs
{
    private const string Tous = "tous";
    private const string Recents = "recents";

    public static TypeSuspension ParserTypeSuspension(string? raw) =>
        (raw ?? string.Empty).Trim().ToUpperInvariant() switch
        {
            ReglesModerationAdmin.TypeSuspensionTemporaire => TypeSuspension.Temporaire,
            ReglesModerationAdmin.TypeSuspensionDefinitive => TypeSuspension.Definitive,
            _ => throw new ModerationValidationException(
                RegleModerationInvalide.TypeSuspensionInvalide,
                "Le type de suspension doit être TEMPORAIRE ou DEFINITIVE."),
        };

    public static FiltreStatutUtilisateur ParserStatut(string? raw) =>
        Normaliser(raw, Tous) switch
        {
            "" or Tous => FiltreStatutUtilisateur.Tous,
            "actifs" => FiltreStatutUtilisateur.Actifs,
            "suspendus" => FiltreStatutUtilisateur.Suspendus,
            _ => throw FiltreInvalide("Filtre de statut utilisateur invalide."),
        };

    public static FiltreSignalementUtilisateur ParserSignalements(string? raw) =>
        Normaliser(raw, Tous) switch
        {
            "" or Tous => FiltreSignalementUtilisateur.Tous,
            "signales" => FiltreSignalementUtilisateur.Signales,
            "haute_priorite" => FiltreSignalementUtilisateur.HautePriorite,
            "aucun" => FiltreSignalementUtilisateur.Aucun,
            _ => throw FiltreInvalide("Filtre de signalements invalide."),
        };

    public static TypeCompteAdmin? ParserTypeCompte(string? raw) =>
        Normaliser(raw, Tous) switch
        {
            "" or Tous => null,
            "client" => TypeCompteAdmin.Client,
            "proprietaire" => TypeCompteAdmin.ProprietaireParticulier,
            "agent" => TypeCompteAdmin.AgentImmobilier,
            "notaire" => TypeCompteAdmin.Notaire,
            "administrateur" => TypeCompteAdmin.Administrateur,
            _ => throw FiltreInvalide("Filtre de type de compte invalide."),
        };

    public static TriUtilisateurAdmin ParserTri(string? raw) =>
        Normaliser(raw, Recents) switch
        {
            "" or Recents => TriUtilisateurAdmin.Recents,
            "anciens" => TriUtilisateurAdmin.Anciens,
            "signalements" => TriUtilisateurAdmin.Signalements,
            "nom" => TriUtilisateurAdmin.Nom,
            _ => throw FiltreInvalide("Critère de tri invalide."),
        };

    private static string Normaliser(string? raw, string valeurParDefaut) =>
        (raw ?? valeurParDefaut).Trim().ToLowerInvariant();

    private static ModerationValidationException FiltreInvalide(string message) =>
        new(RegleModerationInvalide.FiltreInvalide, message);
}
