using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Retire le rôle de gestionnaire d'un autre gestionnaire de la même agence (N4 / D1) :
/// la personne devient simple agent, reste rattachée à l'agence et conserve ses annonces.
/// Garde-fous : non-gestionnaire ou autre agence (403), soi-même ou dernier gestionnaire (409).
/// </summary>
public sealed class RetraitRoleGestionnaireService : IRetraitRoleGestionnaireService
{
    private readonly IGestionAgenceRepository _gestionRepository;
    private readonly IRetraitRoleGestionnaireRepository _retraitRepository;
    private readonly IEquipeAgenceRepository _equipeRepository;

    public RetraitRoleGestionnaireService(
        IGestionAgenceRepository gestionRepository,
        IRetraitRoleGestionnaireRepository retraitRepository,
        IEquipeAgenceRepository equipeRepository)
    {
        _gestionRepository = gestionRepository;
        _retraitRepository = retraitRepository;
        _equipeRepository = equipeRepository;
    }

    public async Task<ResultatRetraitRoleGestionnaire> RetirerRoleAsync(
        string identityUserId,
        int agentId,
        CancellationToken cancellationToken)
    {
        int agenceId = await AccesGestionnaireAgence.GetAgenceIdAsync(
            _gestionRepository, identityUserId, cancellationToken);

        var cible = await _retraitRepository.FindCibleAsync(agentId, cancellationToken)
            ?? throw new AgentNotFoundException();

        if (cible.AgenceId != agenceId)
        {
            throw new AgentAutreAgenceInterditException();
        }

        if (string.Equals(cible.IdentityUserId, identityUserId, StringComparison.Ordinal))
        {
            throw new ConflitEquipeAgenceException(
                ConflitEquipeAgence.RetraitDeSoiMeme,
                "Vous ne pouvez pas vous retirer votre propre rôle de gestionnaire.");
        }

        if (!cible.EstGestionnaire)
        {
            throw new ConflitEquipeAgenceException(
                ConflitEquipeAgence.NonGestionnaire,
                "Ce membre n'a pas le rôle de gestionnaire.");
        }

        if (await _retraitRepository.CountGestionnairesAsync(agenceId, cancellationToken) <= 1)
        {
            throw new ConflitEquipeAgenceException(
                ConflitEquipeAgence.DernierGestionnaire,
                "L'agence doit conserver au moins un gestionnaire.");
        }

        if (!await _retraitRepository.RetirerRoleGestionnaireAsync(agentId, agenceId, cancellationToken))
        {
            if (await _retraitRepository.CountGestionnairesAsync(agenceId, cancellationToken) <= 1)
            {
                throw new ConflitEquipeAgenceException(
                    ConflitEquipeAgence.DernierGestionnaire,
                    "L'agence doit conserver au moins un gestionnaire.");
            }

            throw new AgentNotFoundException();
        }

        var membre = await _equipeRepository.FindMembreAsync(agenceId, agentId, cancellationToken)
            ?? throw new AgentNotFoundException();

        return new ResultatRetraitRoleGestionnaire(agenceId, membre);
    }
}
