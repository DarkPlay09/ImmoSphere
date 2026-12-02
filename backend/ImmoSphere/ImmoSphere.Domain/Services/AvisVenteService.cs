using ImmoSphere.Domain.Core.Avis;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

/// <summary>
/// Avis de l'acheteur sur le vendeur d'une vente (UC13) : un seul avis par vente, message et note obligatoires.
/// L'utilisateur vient toujours du jeton ; la vente d'un autre est traitée comme une vente inconnue.
/// </summary>
public class AvisVenteService : IAvisVenteService
{
    private readonly IAvisVenteRepository _repository;
    private readonly TimeProvider _timeProvider;

    public AvisVenteService(IAvisVenteRepository repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public Task<IReadOnlyList<AchatAvis>> GetMesAchatsAsync(
        string identityUserId,
        CancellationToken cancellationToken = default) =>
        _repository.GetAchatsAsync(identityUserId, cancellationToken);

    public async Task<AvisVente> PublierAsync(
        string identityUserId,
        int venteId,
        int? note,
        string? commentaire,
        CancellationToken cancellationToken = default)
    {
        int noteValide = ValiderNote(note);
        string commentaireValide = ValiderCommentaire(commentaire);

        var vente = await GetVenteAcheteeAsync(identityUserId, venteId, cancellationToken);
        if (vente.AvisId is not null)
        {
            throw new AvisAlreadyExistsException(venteId);
        }

        var avis = new NouvelAvisVente(
            vente.Id,
            vente.AcheteurId,
            vente.VendeurId,
            noteValide,
            commentaireValide,
            _timeProvider.GetUtcNow().UtcDateTime);

        return await _repository.AddAsync(avis, cancellationToken);
    }

    public async Task SupprimerAsync(string identityUserId, int venteId, CancellationToken cancellationToken = default)
    {
        var vente = await GetVenteAcheteeAsync(identityUserId, venteId, cancellationToken);
        if (vente.AvisId is not int avisId)
        {
            throw new AvisNotFoundException(venteId);
        }

        await _repository.DeleteAsync(venteId, avisId, cancellationToken);
    }

    private async Task<VenteAchetee> GetVenteAcheteeAsync(
        string identityUserId,
        int venteId,
        CancellationToken cancellationToken) =>
        await _repository.FindVenteAcheteeAsync(identityUserId, venteId, cancellationToken)
        ?? throw new VenteNotFoundException(venteId);

    private static int ValiderNote(int? note)
    {
        if (note is not int valeur || valeur < RepartitionNote.NoteMin || valeur > RepartitionNote.NoteMax)
        {
            throw new AvisVenteInvalideException(
                RegleAvisVente.NoteInvalide,
                $"La note doit être un entier entre {RepartitionNote.NoteMin} et {RepartitionNote.NoteMax}.");
        }

        return valeur;
    }

    /// <summary>Le message est nettoyé des espaces en début et en fin, puis contrôlé ; il reste du texte brut.</summary>
    private static string ValiderCommentaire(string? commentaire)
    {
        string nettoye = commentaire?.Trim() ?? string.Empty;

        if (nettoye.Length == 0)
        {
            throw new AvisVenteInvalideException(RegleAvisVente.CommentaireRequis, "Le message est obligatoire.");
        }

        if (nettoye.Length > AvisVente.CommentaireLongueurMax)
        {
            throw new AvisVenteInvalideException(
                RegleAvisVente.CommentaireTropLong,
                $"Le message ne peut pas dépasser {AvisVente.CommentaireLongueurMax} caractères.");
        }

        return nettoye;
    }
}
