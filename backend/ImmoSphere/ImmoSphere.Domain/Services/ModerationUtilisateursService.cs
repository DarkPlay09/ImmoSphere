using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>Règles métier de gestion et modération des utilisateurs (UC 32, US 32.1 à 32.5).</summary>
public sealed class ModerationUtilisateursService : IModerationUtilisateursService
{
    private readonly IAdminAccesService _accesService;
    private readonly IModerationUtilisateursRepository _repository;
    private readonly INotificationModerationService _notificationService;
    private readonly TimeProvider _timeProvider;

    public ModerationUtilisateursService(
        IAdminAccesService accesService,
        IModerationUtilisateursRepository repository,
        INotificationModerationService notificationService,
        TimeProvider timeProvider)
    {
        _accesService = accesService;
        _repository = repository;
        _notificationService = notificationService;
        _timeProvider = timeProvider;
    }

    public async Task<PageUtilisateursAdmin> ListAsync(
        string currentIdentityUserId,
        string? recherche,
        string? statut,
        string? signalements,
        string? typeCompte,
        string? tri,
        int page,
        int taillePage,
        CancellationToken cancellationToken = default)
    {
        await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);

        ValidationModerationAdmin.ValiderPagination(page, taillePage);
        var criteres = new RechercheUtilisateursAdmin(
            ValidationModerationAdmin.NormaliserRecherche(recherche),
            ParserStatut(statut),
            ParserSignalements(signalements),
            ParserTypeCompte(typeCompte),
            ParserTri(tri),
            page,
            taillePage);

        return await _repository.ListAsync(criteres, _timeProvider.GetUtcNow(), cancellationToken);
    }

    public async Task<UtilisateurAdminDetail> GetDetailAsync(
        string currentIdentityUserId,
        int utilisateurId,
        CancellationToken cancellationToken = default)
    {
        await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        if (utilisateurId <= 0)
        {
            throw new ModerationNotFoundException(RessourceModeration.Utilisateur, "Utilisateur introuvable.");
        }

        return await _repository.GetDetailAsync(utilisateurId, _timeProvider.GetUtcNow(), cancellationToken)
            ?? throw new ModerationNotFoundException(RessourceModeration.Utilisateur, "Utilisateur introuvable.");
    }

    public async Task<AvertissementUtilisateur> AvertirAsync(
        string currentIdentityUserId,
        int utilisateurId,
        string? message,
        CancellationToken cancellationToken = default)
    {
        var admin = await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        if (utilisateurId <= 0)
        {
            throw new ModerationNotFoundException(RessourceModeration.Utilisateur, "Utilisateur introuvable.");
        }

        string messageValide = ValidationModerationAdmin.ValiderMotifObligatoire(
            message,
            RegleModerationInvalide.MessageObligatoire);

        var (cible, avertissement) = await _repository.AvertirAsync(
            utilisateurId,
            admin.Id,
            messageValide,
            _timeProvider.GetUtcNow(),
            cancellationToken);

        if (cible is null)
        {
            throw new ModerationNotFoundException(RessourceModeration.Utilisateur, "Utilisateur introuvable.");
        }

        if (cible.EstAdministrateur || avertissement is null)
        {
            throw new ModerationConflitException(
                ConflitModeration.ModerationAdminInterdite,
                "Un administrateur ne peut pas être modéré depuis la gestion des utilisateurs.");
        }

        await _notificationService.NotifierAvertissementAsync(cible.Email, cible.Prenom, messageValide);
        return avertissement;
    }

    public async Task<SuspensionActive> SuspendreAsync(
        string currentIdentityUserId,
        int utilisateurId,
        string? type,
        int? dureeJours,
        string? motif,
        CancellationToken cancellationToken = default)
    {
        var admin = await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        if (utilisateurId <= 0)
        {
            throw new ModerationNotFoundException(RessourceModeration.Utilisateur, "Utilisateur introuvable.");
        }

        var typeSuspension = ParserTypeSuspension(type);
        string motifValide = ValidationModerationAdmin.ValiderMotifObligatoire(
            motif,
            RegleModerationInvalide.MotifObligatoire);

        var nowUtc = _timeProvider.GetUtcNow();
        DateTimeOffset? dateFinUtc = CalculerDateFin(typeSuspension, dureeJours, nowUtc);

        var (resultat, cible, suspension) = await _repository.SuspendreAsync(
            utilisateurId,
            admin.Id,
            typeSuspension,
            motifValide,
            nowUtc,
            dateFinUtc,
            cancellationToken);

        VerifierResultatSuspension(resultat, suspension);

        await _notificationService.NotifierSuspensionAsync(
            cible!.Email,
            cible.Prenom,
            typeSuspension,
            dateFinUtc,
            motifValide);

        return suspension!;
    }

    public async Task ReactiverAsync(
        string currentIdentityUserId,
        int utilisateurId,
        CancellationToken cancellationToken = default)
    {
        var admin = await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        if (utilisateurId <= 0)
        {
            throw new ModerationNotFoundException(RessourceModeration.Utilisateur, "Utilisateur introuvable.");
        }

        var (resultat, cible) = await _repository.ReactiverAsync(
            utilisateurId,
            admin.Id,
            _timeProvider.GetUtcNow(),
            cancellationToken);

        switch (resultat)
        {
            case ResultatReactivationUtilisateur.UtilisateurIntrouvable:
                throw new ModerationNotFoundException(RessourceModeration.Utilisateur, "Utilisateur introuvable.");
            case ResultatReactivationUtilisateur.NonSuspendu:
                throw new ModerationConflitException(
                    ConflitModeration.UtilisateurNonSuspendu,
                    "Ce compte n'est pas actuellement suspendu.");
        }

        if (cible is not null)
        {
            await _notificationService.NotifierReactivationAsync(cible.Email, cible.Prenom);
        }
    }

    private static void VerifierResultatSuspension(
        ResultatSuspensionUtilisateur resultat,
        SuspensionActive? suspension)
    {
        switch (resultat)
        {
            case ResultatSuspensionUtilisateur.UtilisateurIntrouvable:
                throw new ModerationNotFoundException(RessourceModeration.Utilisateur, "Utilisateur introuvable.");
            case ResultatSuspensionUtilisateur.AdministrateurInterdit:
                throw new ModerationConflitException(
                    ConflitModeration.ModerationAdminInterdite,
                    "Un administrateur ne peut pas être suspendu depuis la modération des utilisateurs.");
            case ResultatSuspensionUtilisateur.DejaSuspendu:
                var decision = suspension is not null
                    ? new DecisionModeration(suspension.Motif, suspension.DateDebutUtc)
                    : null;
                throw new ModerationConflitException(
                    ConflitModeration.UtilisateurDejaSuspendu,
                    "Ce compte est déjà suspendu.",
                    decision);
        }
    }

    private static DateTimeOffset? CalculerDateFin(
        TypeSuspension type,
        int? dureeJours,
        DateTimeOffset nowUtc)
    {
        if (type == TypeSuspension.Definitive)
        {
            return null;
        }

        if (dureeJours is null
            || dureeJours < ReglesModerationAdmin.DureeSuspensionMinJours
            || dureeJours > ReglesModerationAdmin.DureeSuspensionMaxJours)
        {
            throw new ModerationValidationException(
                RegleModerationInvalide.DureeSuspensionInvalide,
                $"La durée d'une suspension temporaire doit être comprise entre {ReglesModerationAdmin.DureeSuspensionMinJours} et {ReglesModerationAdmin.DureeSuspensionMaxJours} jours.");
        }

        return nowUtc.AddDays(dureeJours.Value);
    }

    private static TypeSuspension ParserTypeSuspension(string? raw) =>
        (raw ?? string.Empty).Trim().ToUpperInvariant() switch
        {
            ReglesModerationAdmin.TypeSuspensionTemporaire => TypeSuspension.Temporaire,
            ReglesModerationAdmin.TypeSuspensionDefinitive => TypeSuspension.Definitive,
            _ => throw new ModerationValidationException(
                RegleModerationInvalide.TypeSuspensionInvalide,
                "Le type de suspension doit être TEMPORAIRE ou DEFINITIVE."),
        };

    private static FiltreStatutUtilisateur ParserStatut(string? raw) =>
        (raw ?? "tous").Trim().ToLowerInvariant() switch
        {
            "" or "tous" => FiltreStatutUtilisateur.Tous,
            "actifs" => FiltreStatutUtilisateur.Actifs,
            "suspendus" => FiltreStatutUtilisateur.Suspendus,
            _ => throw new ModerationValidationException(
                RegleModerationInvalide.FiltreInvalide,
                "Filtre de statut utilisateur invalide."),
        };

    private static FiltreSignalementUtilisateur ParserSignalements(string? raw) =>
        (raw ?? "tous").Trim().ToLowerInvariant() switch
        {
            "" or "tous" => FiltreSignalementUtilisateur.Tous,
            "signales" => FiltreSignalementUtilisateur.Signales,
            "haute_priorite" => FiltreSignalementUtilisateur.HautePriorite,
            "aucun" => FiltreSignalementUtilisateur.Aucun,
            _ => throw new ModerationValidationException(
                RegleModerationInvalide.FiltreInvalide,
                "Filtre de signalements invalide."),
        };

    private static TypeCompteAdmin? ParserTypeCompte(string? raw) =>
        (raw ?? "tous").Trim().ToLowerInvariant() switch
        {
            "" or "tous" => null,
            "client" => TypeCompteAdmin.Client,
            "proprietaire" => TypeCompteAdmin.ProprietaireParticulier,
            "agent" => TypeCompteAdmin.AgentImmobilier,
            "notaire" => TypeCompteAdmin.Notaire,
            "administrateur" => TypeCompteAdmin.Administrateur,
            _ => throw new ModerationValidationException(
                RegleModerationInvalide.FiltreInvalide,
                "Filtre de type de compte invalide."),
        };

    private static TriUtilisateurAdmin ParserTri(string? raw) =>
        (raw ?? "recents").Trim().ToLowerInvariant() switch
        {
            "" or "recents" => TriUtilisateurAdmin.Recents,
            "anciens" => TriUtilisateurAdmin.Anciens,
            "signalements" => TriUtilisateurAdmin.Signalements,
            "nom" => TriUtilisateurAdmin.Nom,
            _ => throw new ModerationValidationException(
                RegleModerationInvalide.FiltreInvalide,
                "Critère de tri invalide."),
        };
}
