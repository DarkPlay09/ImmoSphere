
using ImmoSphere.Domain.Core.Bien;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Domain.Services.Interfaces;

namespace ImmoSphere.Domain.Services;

public sealed class HistoriqueConsultationBienService
    : IHistoriqueConsultationBienService
{
    public const int MaxHistorySize = 10;

    private readonly IHistoriqueConsultationBienRepository
        _repository;

    public HistoriqueConsultationBienService(
        IHistoriqueConsultationBienRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<ConsultationBien>> GetRecentAsync(
        string identityUserId,
        CancellationToken cancellationToken = default)
    {
        var utilisateurId = await GetUtilisateurIdAsync(
            identityUserId,
            cancellationToken);

        return await _repository.GetRecentAsync(
            utilisateurId,
            MaxHistorySize,
            cancellationToken);
    }

    public async Task RecordAsync(
        string identityUserId,
        int bienId,
        CancellationToken cancellationToken = default)
    {
        if (bienId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(bienId),
                "L'identifiant du bien doit être positif.");
        }

        var utilisateurId = await GetUtilisateurIdAsync(
            identityUserId,
            cancellationToken);

        var recorded = await _repository.RecordAsync(
            utilisateurId,
            bienId,
            MaxHistorySize,
            cancellationToken);

        if (!recorded)
        {
            throw new KeyNotFoundException(
                "Le bien demandé est introuvable ou indisponible.");
        }
    }

    public async Task ClearAsync(
        string identityUserId,
        CancellationToken cancellationToken = default)
    {
        var utilisateurId = await GetUtilisateurIdAsync(
            identityUserId,
            cancellationToken);

        await _repository.ClearAsync(
            utilisateurId,
            cancellationToken);
    }

    private async Task<int> GetUtilisateurIdAsync(
        string identityUserId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            throw new UnauthorizedAccessException(
                "L'utilisateur doit être authentifié.");
        }

        var utilisateurId =
            await _repository.FindUtilisateurIdAsync(
                identityUserId,
                cancellationToken);

        if (utilisateurId is null)
        {
            throw new UnauthorizedAccessException(
                "Aucun profil utilisateur associé à ce compte.");
        }

        return utilisateurId.Value;
    }
}
