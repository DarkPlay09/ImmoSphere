using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Équipe de l'agence de l'agent gestionnaire (UC26, US 26.2). Même règle d'accès que le profil de l'agence :
/// l'agence vient de l'utilisateur connecté, jamais d'un identifiant envoyé par le client.
/// </summary>
public sealed class EquipeAgenceService : IEquipeAgenceService
{
    private readonly IGestionAgenceRepository _gestionRepository;
    private readonly IEquipeAgenceRepository _equipeRepository;

    public EquipeAgenceService(IGestionAgenceRepository gestionRepository, IEquipeAgenceRepository equipeRepository)
    {
        _gestionRepository = gestionRepository;
        _equipeRepository = equipeRepository;
    }

    public async Task<IReadOnlyList<MembreEquipeAgence>> ListMembresAsync(
        string identityUserId,
        string? recherche,
        string? codeRole,
        CancellationToken cancellationToken)
    {
        int agenceId = await AccesGestionnaireAgence.GetAgenceIdAsync(_gestionRepository, identityUserId, cancellationToken);
        var criteres = new RechercheEquipeAgence(NormaliserTexte(recherche), LireRole(codeRole));

        return await _equipeRepository.ListMembresAsync(
            agenceId, criteres, ReferentielEquipeAgence.NombreMaxMembres, cancellationToken);
    }

    private static string? NormaliserTexte(string? recherche)
    {
        string? texte = string.IsNullOrWhiteSpace(recherche) ? null : recherche.Trim();
        if (texte?.Length > ReferentielEquipeAgence.LongueurMaxRecherche)
        {
            throw new ProfilAgenceInvalideException(RegleProfilAgence.TexteTropLong, "La recherche est trop longue.");
        }

        return texte;
    }

    private static RoleMembreEquipe? LireRole(string? codeRole)
    {
        if (string.IsNullOrWhiteSpace(codeRole))
        {
            return null;
        }

        return ReferentielEquipeAgence.CodesRole.TryGetValue(codeRole.Trim(), out var role)
            ? role
            : throw new ProfilAgenceInvalideException(RegleProfilAgence.ValeurInconnue, "Rôle inconnu.");
    }
}
