using ImmoSphere.Domain.Core.Financement;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.VisualBasic.FileIO;

namespace ImmoSphere.Infrastructure.Financement;

public sealed class CacheTauxHypothecaireReference(
    IMemoryCache cache,
    TimeProvider horloge,
    ILogger<CacheTauxHypothecaireReference> logger)
    : IDisposable
{
    // ==========================================
    // CONFIGURATION DU CACHE
    // ==========================================

    private const string CleCache =
        "Financement:TauxHypothecaireReference:Bce";

    private static readonly TimeSpan DureeValidite =
        TimeSpan.FromHours(24);

    private static readonly TimeSpan DureeConservation =
        TimeSpan.FromDays(7);

    private static readonly TimeSpan DelaiNouvelleTentative =
        TimeSpan.FromMinutes(5);

    private readonly SemaphoreSlim _verrou = new(1, 1);

    // ==========================================
    // RÉCUPÉRATION DU TAUX
    // ==========================================

    public async Task<ResultatTauxHypothecaireReference> ObtenirAsync(
        IFournisseurTauxHypothecaireReference fournisseur,
        CancellationToken cancellationToken = default)
    {
        await _verrou.WaitAsync(cancellationToken);

        try
        {
            var maintenant = horloge.GetUtcNow();

            cache.TryGetValue<EntreeCache>(
                CleCache,
                out var entree);

            if (entree is not null &&
                maintenant < entree.ProchaineTentative)
            {
                return CreerResultat(entree, maintenant);
            }

            return await ActualiserAsync(
                fournisseur,
                entree?.Taux,
                cancellationToken);
        }
        finally
        {
            _verrou.Release();
        }
    }

    // ==========================================
    // ACTUALISATION DES DONNÉES
    // ==========================================

    private async Task<ResultatTauxHypothecaireReference> ActualiserAsync(
        IFournisseurTauxHypothecaireReference fournisseur,
        TauxHypothecaireReference? dernierTaux,
        CancellationToken cancellationToken)
    {
        try
        {
            var taux = await fournisseur.ObtenirDernierTauxAsync(
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            var maintenant = horloge.GetUtcNow();

            var entree = new EntreeCache(
                Taux: taux,
                ProchaineTentative: maintenant.Add(DureeValidite),
                ActualisationIndisponible: false);

            Enregistrer(entree);

            return new ResultatTauxHypothecaireReference(
                taux,
                ActualisationIndisponible: false);
        }
        catch (Exception exception) when (
            !cancellationToken.IsCancellationRequested &&
            exception is HttpRequestException
                or InvalidDataException
                or MalformedLineException
                or OperationCanceledException)
        {
            logger.LogWarning(
                exception,
                "Impossible d'actualiser le taux hypothécaire BCE.");

            var maintenant = horloge.GetUtcNow();

            var tauxUtilisable = EstUtilisable(
                dernierTaux,
                maintenant)
                    ? dernierTaux
                    : null;

            var entree = new EntreeCache(
                Taux: tauxUtilisable,
                ProchaineTentative:
                    maintenant.Add(DelaiNouvelleTentative),
                ActualisationIndisponible: true);

            Enregistrer(entree);

            return CreerResultat(
                entree,
                maintenant,
                exception);
        }
    }

    // ==========================================
    // GESTION DU CACHE
    // ==========================================

    private static bool EstUtilisable(
        TauxHypothecaireReference? taux,
        DateTimeOffset maintenant)
    {
        return taux is not null &&
            maintenant - taux.RecupereLe < DureeConservation;
    }

    private static ResultatTauxHypothecaireReference CreerResultat(
        EntreeCache entree,
        DateTimeOffset maintenant,
        Exception? exception = null)
    {
        if (entree.Taux is null ||
            !EstUtilisable(entree.Taux, maintenant))
        {
            throw new TauxHypothecaireIndisponibleException(
                exception);
        }

        return new ResultatTauxHypothecaireReference(
            entree.Taux,
            entree.ActualisationIndisponible);
    }

    private void Enregistrer(EntreeCache entree)
    {
        cache.Set(
            CleCache,
            entree,
            DureeConservation);
    }

    public void Dispose()
    {
        _verrou.Dispose();
    }

    // ==========================================
    // MODÈLE INTERNE DU CACHE
    // ==========================================

    private sealed record EntreeCache(
        TauxHypothecaireReference? Taux,
        DateTimeOffset ProchaineTentative,
        bool ActualisationIndisponible
    );
}