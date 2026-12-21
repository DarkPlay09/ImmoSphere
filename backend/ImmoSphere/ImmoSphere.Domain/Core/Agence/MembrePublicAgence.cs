namespace ImmoSphere.Domain.Core.Agence;

/// <summary>
/// Membre actif d'une agence affiché sur sa page publique (UC37, KAN-447).
/// Contient uniquement les informations publiques autorisées : identifiant, nom, photo et téléphone professionnel.
/// </summary>
public sealed record MembrePublicAgence(
    int Id,
    string Prenom,
    string Nom,
    string? Photo,
    string? Telephone,
    bool EstGestionnaire = false);
