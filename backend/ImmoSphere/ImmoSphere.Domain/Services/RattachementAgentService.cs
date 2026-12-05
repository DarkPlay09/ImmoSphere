using System.Net.Mail;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Ajout d'un professionnel existant à l'équipe et retrait d'un agent (UC27).
/// L'agence vient toujours du gestionnaire connecté ; un compte inexistant, non professionnel ou d'une autre agence
/// reçoit le même refus, pour ne rien révéler.
/// </summary>
public sealed class RattachementAgentService : IRattachementAgentService
{
    private readonly IGestionAgenceRepository _gestionRepository;
    private readonly IRattachementAgentRepository _rattachementRepository;
    private readonly IEquipeAgenceRepository _equipeRepository;
    private readonly INotificationEquipeAgence _notification;

    public RattachementAgentService(
        IGestionAgenceRepository gestionRepository,
        IRattachementAgentRepository rattachementRepository,
        IEquipeAgenceRepository equipeRepository,
        INotificationEquipeAgence notification)
    {
        _gestionRepository = gestionRepository;
        _rattachementRepository = rattachementRepository;
        _equipeRepository = equipeRepository;
        _notification = notification;
    }

    public async Task<CandidatEquipeAgence> RechercherCandidatAsync(
        string identityUserId,
        string? email,
        CancellationToken cancellationToken)
    {
        int agenceId = await AccesGestionnaireAgence.GetAgenceIdAsync(_gestionRepository, identityUserId, cancellationToken);
        var professionnel = await TrouverProfessionnelAsync(email, cancellationToken);

        return new CandidatEquipeAgence(
            professionnel.Id,
            professionnel.Prenom,
            professionnel.Nom,
            professionnel.Email,
            professionnel.Role,
            Etat(professionnel.AgenceId, agenceId));
    }

    public async Task<MembreEquipeAgence> AjouterAsync(
        string identityUserId,
        string? email,
        CancellationToken cancellationToken)
    {
        int agenceId = await AccesGestionnaireAgence.GetAgenceIdAsync(_gestionRepository, identityUserId, cancellationToken);
        var professionnel = await TrouverProfessionnelAsync(email, cancellationToken);
        ExigerSansAgence(Etat(professionnel.AgenceId, agenceId));

        if (!await _rattachementRepository.RattacherAsync(professionnel.Id, agenceId, cancellationToken))
        {
            // Un autre gestionnaire l'a rattaché entre la lecture et la mise à jour : on relit pour le bon code.
            var actuel = await TrouverProfessionnelAsync(email, cancellationToken);
            ExigerSansAgence(Etat(actuel.AgenceId, agenceId));
            ExigerSansAgence(EtatRattachementProfessionnel.AutreAgence);
        }

        var membre = await _equipeRepository.FindMembreAsync(agenceId, professionnel.Id, cancellationToken)
            ?? throw new AgentNotFoundException();
        await _notification.NotifierRattachementAsync(
            professionnel.Email, professionnel.Prenom, await NomAgenceAsync(agenceId, cancellationToken));
        return membre;
    }

    public async Task RetirerAsync(string identityUserId, int agentId, CancellationToken cancellationToken)
    {
        int agenceId = await AccesGestionnaireAgence.GetAgenceIdAsync(_gestionRepository, identityUserId, cancellationToken);
        var agent = await _rattachementRepository.FindAgentAsync(agenceId, agentId, cancellationToken)
            ?? throw new AgentNotFoundException();
        await VerifierRetraitPossibleAsync(agent, agenceId, identityUserId, cancellationToken);

        if (!await _rattachementRepository.DetacherAsync(agent.Id, agenceId, cancellationToken))
        {
            throw new AgentNotFoundException();
        }

        if (agent.Email is { } adresse)
        {
            await _notification.NotifierRetraitAsync(
                adresse, agent.Prenom, await NomAgenceAsync(agenceId, cancellationToken));
        }
    }

    private async Task VerifierRetraitPossibleAsync(
        AgentARetirer agent,
        int agenceId,
        string identityUserId,
        CancellationToken cancellationToken)
    {
        if (agent.IdentityUserId == identityUserId)
        {
            throw new ConflitEquipeAgenceException(
                ConflitEquipeAgence.RetraitDeSoiMeme, "Un gestionnaire ne peut pas se retirer lui-même.");
        }

        if (agent.EstGestionnaire
            && await _rattachementRepository.CountGestionnairesAsync(agenceId, cancellationToken) <= 1)
        {
            throw new ConflitEquipeAgenceException(
                ConflitEquipeAgence.DernierGestionnaire, "Le dernier gestionnaire de l'agence ne peut pas être retiré.");
        }

        // Aucune réattribution des annonces n'existe encore : le retrait est refusé tant qu'il en a en cours.
        if (await _rattachementRepository.HasAnnoncesEnCoursAsync(agent.Id, cancellationToken))
        {
            throw new ConflitEquipeAgenceException(
                ConflitEquipeAgence.AnnoncesEnCours, "L'agent a encore des annonces en cours.");
        }
    }

    private async Task<ProfessionnelTrouve> TrouverProfessionnelAsync(string? email, CancellationToken cancellationToken) =>
        await _rattachementRepository.FindProfessionnelAsync(NormaliserEmail(email), cancellationToken)
        ?? throw new AgentNotFoundException();

    private async Task<string> NomAgenceAsync(int agenceId, CancellationToken cancellationToken) =>
        (await _gestionRepository.GetProfilAsync(agenceId, cancellationToken))?.Nom ?? string.Empty;

    /// <summary>Adresse sans espaces autour, bornée et bien formée ; sinon refus.</summary>
    internal static string NormaliserEmail(string? email)
    {
        string adresse = email?.Trim() ?? string.Empty;
        bool valide = adresse.Length is > 0 and <= ReferentielRattachementAgent.LongueurMaxEmail
            && MailAddress.TryCreate(adresse, out var lue)
            && lue.Address == adresse;

        return valide ? adresse : throw new AgentEmailInvalideException();
    }

    private static EtatRattachementProfessionnel Etat(int? agenceDuProfessionnel, int agenceDuGestionnaire) =>
        agenceDuProfessionnel switch
        {
            null => EtatRattachementProfessionnel.AucuneAgence,
            var id when id == agenceDuGestionnaire => EtatRattachementProfessionnel.DejaDansVotreAgence,
            _ => EtatRattachementProfessionnel.AutreAgence,
        };

    private static void ExigerSansAgence(EtatRattachementProfessionnel etat)
    {
        switch (etat)
        {
            case EtatRattachementProfessionnel.DejaDansVotreAgence:
                throw new ConflitEquipeAgenceException(
                    ConflitEquipeAgence.DejaDansVotreAgence, "Le professionnel fait déjà partie de l'agence.");
            case EtatRattachementProfessionnel.AutreAgence:
                throw new ConflitEquipeAgenceException(
                    ConflitEquipeAgence.DansUneAutreAgence, "Le professionnel est rattaché à une autre agence.");
        }
    }
}
