using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Règles métier de la validation des demandes professionnelles (UC 39) :
/// motif obligatoire en cas de refus, demande déjà traitée jamais retraitée (409), demandeur informé.
/// </summary>
public sealed class DemandesProService : IDemandesProService
{
    private const string MessageDemandeIntrouvable = "Demande introuvable.";

    private readonly IAdminAccesService _accesService;
    private readonly IDemandesProRepository _repository;
    private readonly INotificationDemandesProService _notificationService;
    private readonly TimeProvider _timeProvider;

    public DemandesProService(
        IAdminAccesService accesService,
        IDemandesProRepository repository,
        INotificationDemandesProService notificationService,
        TimeProvider timeProvider)
    {
        _accesService = accesService;
        _repository = repository;
        _notificationService = notificationService;
        _timeProvider = timeProvider;
    }

    public async Task<PageDemandesPro> ListAsync(
        string currentIdentityUserId,
        string? recherche,
        string? statut,
        int page,
        int taillePage,
        CancellationToken cancellationToken = default)
    {
        await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        ValidationModerationAdmin.ValiderPagination(page, taillePage);

        var criteres = new RechercheDemandesPro(
            ValidationModerationAdmin.NormaliserRecherche(recherche),
            ParserStatut(statut),
            page,
            taillePage);

        return await _repository.ListAsync(criteres, cancellationToken);
    }

    public async Task<DemandeProDetail> GetDetailAsync(
        string currentIdentityUserId,
        string type,
        string reference,
        CancellationToken cancellationToken = default)
    {
        await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        var referenceDemande = ParserReference(type, reference);

        return await _repository.GetDetailAsync(referenceDemande, cancellationToken)
            ?? throw new ContenuAdminIntrouvableException(RessourceContenuAdmin.DemandePro, MessageDemandeIntrouvable);
    }

    public async Task<FichierJustificatif> GetJustificatifAsync(
        string currentIdentityUserId,
        string type,
        string reference,
        int justificatifId,
        CancellationToken cancellationToken = default)
    {
        await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        var referenceDemande = ParserReference(type, reference);

        return await _repository.GetJustificatifAsync(referenceDemande, justificatifId, cancellationToken)
            ?? throw new ContenuAdminIntrouvableException(RessourceContenuAdmin.Justificatif, "Justificatif introuvable.");
    }

    public Task<DecisionDemandePro> AccepterAsync(
        string currentIdentityUserId,
        string type,
        string reference,
        CancellationToken cancellationToken = default) =>
        DeciderAsync(currentIdentityUserId, type, reference, StatutDemandePro.Acceptee, null, cancellationToken);

    public Task<DecisionDemandePro> RefuserAsync(
        string currentIdentityUserId,
        string type,
        string reference,
        string? motif,
        CancellationToken cancellationToken = default)
    {
        string motifValide = (motif ?? string.Empty).Trim();
        if (motifValide.Length == 0)
        {
            throw new ContenuAdminInvalideException(RegleContenuAdmin.MotifRefusObligatoire, "Le motif du refus est obligatoire.");
        }

        if (motifValide.Length > ReglesModerationAdmin.LongueurMaxMotif)
        {
            throw new ContenuAdminInvalideException(
                RegleContenuAdmin.TexteTropLong,
                $"Le motif ne peut pas dépasser {ReglesModerationAdmin.LongueurMaxMotif} caractères.");
        }

        return DeciderAsync(currentIdentityUserId, type, reference, StatutDemandePro.Refusee, motifValide, cancellationToken);
    }

    private async Task<DecisionDemandePro> DeciderAsync(
        string currentIdentityUserId,
        string type,
        string reference,
        StatutDemandePro statut,
        string? motif,
        CancellationToken cancellationToken)
    {
        var admin = await _accesService.ExigerAccesAsync(currentIdentityUserId, cancellationToken);
        var referenceDemande = ParserReference(type, reference);
        var decision = new DecisionDemandePro(statut, motif, _timeProvider.GetUtcNow());

        var sortie = await _repository.DeciderAsync(referenceDemande, admin.Id, decision, cancellationToken);
        switch (sortie.Resultat)
        {
            case ResultatDecisionDemandePro.DemandeIntrouvable:
                throw new ContenuAdminIntrouvableException(RessourceContenuAdmin.DemandePro, MessageDemandeIntrouvable);
            case ResultatDecisionDemandePro.DejaTraitee:
                throw new DemandeProDejaTraiteeException(sortie.Decision);
        }

        if (!string.IsNullOrWhiteSpace(sortie.EmailDemandeur))
        {
            await _notificationService.NotifierDecisionAsync(
                sortie.EmailDemandeur,
                sortie.PrenomDemandeur ?? string.Empty,
                referenceDemande.Type,
                sortie.EntiteNom ?? string.Empty,
                decision);
        }

        return decision;
    }

    /// <summary>Une référence mal formée est traitée comme une demande introuvable (404).</summary>
    internal static ReferenceDemandePro ParserReference(string? type, string? reference)
    {
        var typeDemande = ReglesDemandesPro.ParserType(type);
        string valeur = (reference ?? string.Empty).Trim();
        bool valide = typeDemande switch
        {
            TypeDemandePro.CreationAgence => int.TryParse(valeur, out int id) && id > 0,
            TypeDemandePro.VerificationNotaire => Guid.TryParse(valeur, out Guid guid) && guid != Guid.Empty,
            _ => false,
        };

        if (!valide)
        {
            throw new ContenuAdminIntrouvableException(RessourceContenuAdmin.DemandePro, MessageDemandeIntrouvable);
        }

        string normalisee = typeDemande == TypeDemandePro.VerificationNotaire
            ? Guid.Parse(valeur).ToString()
            : int.Parse(valeur).ToString(System.Globalization.CultureInfo.InvariantCulture);
        return new ReferenceDemandePro(typeDemande!.Value, normalisee);
    }

    private static StatutDemandePro? ParserStatut(string? raw) =>
        (raw ?? "en_attente").Trim().ToLowerInvariant() switch
        {
            "" or "en_attente" => StatutDemandePro.EnAttente,
            "acceptees" => StatutDemandePro.Acceptee,
            "refusees" => StatutDemandePro.Refusee,
            "toutes" => null,
            _ => throw new ContenuAdminInvalideException(
                RegleContenuAdmin.FiltreInvalide,
                "Filtre de statut de demande invalide."),
        };
}
