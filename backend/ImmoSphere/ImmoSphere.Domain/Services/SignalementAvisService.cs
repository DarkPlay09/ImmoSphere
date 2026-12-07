using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Règles métier partagées pour le signalement d'un avis (US 9.3 et US 23.2) :
/// validation du motif prédéfini et du commentaire facultatif, unicité par auteur,
/// vérification d'appartenance côté agence et conservation de la visibilité de l'avis.
/// </summary>
public sealed class SignalementAvisService : ISignalementAvisService
{
    private static readonly IReadOnlySet<int> AucunAvisSignale = new HashSet<int>();

    private readonly ISignalementAvisRepository _signalementRepository;
    private readonly IGestionAgenceRepository _gestionAgenceRepository;
    private readonly TimeProvider _timeProvider;

    public SignalementAvisService(
        ISignalementAvisRepository signalementRepository,
        IGestionAgenceRepository gestionAgenceRepository,
        TimeProvider? timeProvider = null)
    {
        _signalementRepository = signalementRepository;
        _gestionAgenceRepository = gestionAgenceRepository;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<SignalementAvis> SignalerPublicAsync(
        string identityUserId,
        int avisId,
        string? motif,
        string? commentaire,
        CancellationToken cancellationToken = default)
    {
        string motifValide = ValiderMotif(motif);
        string? commentaireNettoye = NormaliserCommentaire(commentaire);

        if (avisId <= 0)
        {
            throw new AvisSignalementIntrouvableException(avisId);
        }

        int auteurSignalementId = await _signalementRepository.FindUtilisateurIdAsync(identityUserId, cancellationToken)
            ?? throw new AvisSignalementIntrouvableException(avisId);

        var cible = await _signalementRepository.FindAvisPublicAsync(avisId, cancellationToken)
            ?? throw new AvisSignalementIntrouvableException(avisId);

        if (cible.AuteurAvisId == auteurSignalementId)
        {
            throw new SignalementPropreAvisException(avisId);
        }

        return await EnregistrerSiInexistantAsync(
            avisId,
            auteurSignalementId,
            motifValide,
            commentaireNettoye,
            cancellationToken);
    }

    public async Task<SignalementAvis> SignalerParAgenceAsync(
        string identityUserId,
        int avisId,
        string? motif,
        string? commentaire,
        CancellationToken cancellationToken = default)
    {
        int agenceId = await AccesGestionnaireAgence.GetAgenceIdAsync(
            _gestionAgenceRepository,
            identityUserId,
            cancellationToken);

        string motifValide = ValiderMotif(motif);
        string? commentaireNettoye = NormaliserCommentaire(commentaire);

        if (avisId <= 0)
        {
            throw new AvisSignalementIntrouvableException(avisId);
        }

        var cible = await _signalementRepository.FindAvisPublicAsync(avisId, cancellationToken);
        if (cible is null || cible.AgenceIdEvaluee != agenceId)
        {
            // Jamais 403 : ne révèle pas l'existence d'un avis d'une autre agence.
            throw new AvisSignalementIntrouvableException(avisId);
        }

        int auteurSignalementId = await _signalementRepository.FindUtilisateurIdAsync(identityUserId, cancellationToken)
            ?? throw new AvisSignalementIntrouvableException(avisId);

        return await EnregistrerSiInexistantAsync(
            avisId,
            auteurSignalementId,
            motifValide,
            commentaireNettoye,
            cancellationToken);
    }

    public async Task<IReadOnlySet<int>> GetAvisSignalesParUtilisateurAsync(
        string? identityUserId,
        IReadOnlyCollection<int> avisIds,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(identityUserId) || avisIds.Count == 0)
        {
            return AucunAvisSignale;
        }

        int? utilisateurId = await _signalementRepository.FindUtilisateurIdAsync(identityUserId, cancellationToken);
        if (utilisateurId is null)
        {
            return AucunAvisSignale;
        }

        return await _signalementRepository.GetAvisSignalesParUtilisateurAsync(
            utilisateurId.Value,
            avisIds,
            cancellationToken);
    }

    private async Task<SignalementAvis> EnregistrerSiInexistantAsync(
        int avisId,
        int auteurSignalementId,
        string motif,
        string? commentaire,
        CancellationToken cancellationToken)
    {
        if (await _signalementRepository.ExisteAsync(avisId, auteurSignalementId, cancellationToken))
        {
            throw new AvisDejaSignaleException(avisId);
        }

        DateTime maintenantUtc = _timeProvider.GetUtcNow().UtcDateTime;
        return await _signalementRepository.CreerAsync(
            avisId,
            auteurSignalementId,
            motif,
            commentaire,
            maintenantUtc,
            cancellationToken);
    }

    private static string ValiderMotif(string? motif)
    {
        string nettoye = motif?.Trim() ?? string.Empty;
        if (nettoye.Length == 0)
        {
            throw new SignalementAvisInvalideException(
                RegleSignalementAvis.MotifRequis,
                "Le motif du signalement est obligatoire.");
        }

        string normalise = nettoye.ToUpperInvariant();
        if (!ReferentielSignalementAvis.EstMotifValide(normalise))
        {
            throw new SignalementAvisInvalideException(
                RegleSignalementAvis.MotifInconnu,
                "Le motif du signalement est invalide.");
        }

        return normalise;
    }

    private static string? NormaliserCommentaire(string? commentaire)
    {
        if (string.IsNullOrWhiteSpace(commentaire))
        {
            return null;
        }

        string nettoye = commentaire.Trim();
        if (nettoye.Length > ReferentielSignalementAvis.LongueurMaxCommentaire)
        {
            throw new SignalementAvisInvalideException(
                RegleSignalementAvis.CommentaireTropLong,
                $"Le commentaire ne peut pas dépasser {ReferentielSignalementAvis.LongueurMaxCommentaire} caractères.");
        }

        return nettoye;
    }
}
