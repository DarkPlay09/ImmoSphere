using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Règles métier de gestion des administrateurs (UC35) :
/// contrôle d'accès, recherche, pagination, attribution (règle 5a) et retrait (règle 5b + 6).
/// </summary>
public sealed class AdministrateurService : IAdministrateurService
{
    public const int LongueurMaxRecherche = 100;
    public const int LongueurMinRechercheCandidat = 2;
    public const int TaillePageParDefaut = 20;
    public const int TaillePageMax = 100;
    public const int LimiteCandidatsParDefaut = 10;
    public const int LimiteCandidatsMax = 25;

    private readonly IAdminAccesService _acces;
    private readonly IAdministrateurRepository _repository;
    private readonly INotificationAdminService _notifications;
    private readonly TimeProvider _clock;

    public AdministrateurService(
        IAdminAccesService acces,
        IAdministrateurRepository repository,
        INotificationAdminService notifications,
        TimeProvider clock)
    {
        _acces = acces;
        _repository = repository;
        _notifications = notifications;
        _clock = clock;
    }

    public async Task<PageAdministrateurs> ListAsync(
        string identityUserId,
        string? recherche,
        int page,
        int taillePage,
        CancellationToken cancellationToken)
    {
        await _acces.ExigerAccesAsync(identityUserId, cancellationToken);

        string? texte = NormaliserRecherche(recherche);
        if (page < 1)
        {
            throw new RechercheAdminInvalideException(RegleRechercheAdmin.PageInvalide, "Numéro de page invalide.");
        }

        if (taillePage < 1 || taillePage > TaillePageMax)
        {
            throw new RechercheAdminInvalideException(RegleRechercheAdmin.TaillePageInvalide, "Taille de page invalide.");
        }

        return await _repository.ListAsync(
            new RechercheAdministrateurs(texte, page, taillePage),
            identityUserId,
            cancellationToken);
    }

    public async Task<IReadOnlyList<CandidatAdministrateur>> SearchCandidatsAsync(
        string identityUserId,
        string? recherche,
        int limite,
        CancellationToken cancellationToken)
    {
        await _acces.ExigerAccesAsync(identityUserId, cancellationToken);

        string? texte = NormaliserRecherche(recherche);
        if (string.IsNullOrEmpty(texte) || texte.Length < LongueurMinRechercheCandidat)
        {
            return [];
        }

        int limiteValidee = limite <= 0 ? LimiteCandidatsParDefaut : Math.Min(limite, LimiteCandidatsMax);
        return await _repository.SearchCandidatsAsync(texte, limiteValidee, cancellationToken);
    }

    public async Task<AdministrateurCompte> AttribuerDroitsAsync(
        string identityUserId,
        int utilisateurId,
        CancellationToken cancellationToken)
    {
        await _acces.ExigerAccesAsync(identityUserId, cancellationToken);

        var (resultat, compte) = await _repository.AttribuerDroitsAsync(
            utilisateurId,
            _clock.GetUtcNow(),
            cancellationToken);

        switch (resultat)
        {
            case ResultatAttributionAdmin.UtilisateurIntrouvable:
                throw new AdminUserNotFoundException();
            case ResultatAttributionAdmin.DejaAdministrateur:
                throw new ConflitAdminException(
                    ConflitAdmin.DejaAdministrateur,
                    "Cet utilisateur est déjà administrateur.");
            case ResultatAttributionAdmin.RoleProfessionnelExistant:
                throw new ConflitAdminException(
                    ConflitAdmin.RoleProfessionnelExistant,
                    "Un compte disposant d'un rôle professionnel ne peut pas devenir administrateur.");
            case ResultatAttributionAdmin.Attribue when compte is not null:
                await _notifications.NotifierAttributionAsync(compte.Email, compte.Prenom);
                return compte;
            default:
                throw new InvalidOperationException("Résultat d'attribution administrateur inattendu.");
        }
    }

    public async Task RetirerDroitsAsync(
        string identityUserId,
        int utilisateurId,
        CancellationToken cancellationToken)
    {
        await _acces.ExigerAccesAsync(identityUserId, cancellationToken);

        var (resultat, compte) = await _repository.RetirerDroitsAsync(utilisateurId, cancellationToken);

        switch (resultat)
        {
            case ResultatRetraitAdmin.UtilisateurIntrouvable:
                throw new AdminUserNotFoundException();
            case ResultatRetraitAdmin.NonAdministrateur:
                throw new ConflitAdminException(
                    ConflitAdmin.DejaRetire,
                    "Les droits administrateur de cet utilisateur ont déjà été retirés.");
            case ResultatRetraitAdmin.DernierAdministrateur:
                throw new ConflitAdminException(
                    ConflitAdmin.DernierAdministrateur,
                    "Impossible de retirer les droits du dernier administrateur.");
            case ResultatRetraitAdmin.Retire when compte is not null:
                await _notifications.NotifierRetraitAsync(compte.Email, compte.Prenom);
                return;
            default:
                throw new InvalidOperationException("Résultat de retrait administrateur inattendu.");
        }
    }

    private static string? NormaliserRecherche(string? recherche)
    {
        if (string.IsNullOrWhiteSpace(recherche))
        {
            return null;
        }

        string nettoye = recherche.Trim();
        if (nettoye.Length > LongueurMaxRecherche)
        {
            throw new RechercheAdminInvalideException(
                RegleRechercheAdmin.TexteTropLong,
                "Le terme de recherche est trop long.");
        }

        return nettoye;
    }
}
