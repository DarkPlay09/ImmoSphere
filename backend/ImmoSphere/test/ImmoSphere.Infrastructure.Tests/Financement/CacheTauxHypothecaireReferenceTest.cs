using ImmoSphere.Domain.Core.Financement;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Financement;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImmoSphere.Infrastructure.Tests.Financement;

[TestClass]
public sealed class CacheTauxHypothecaireReferenceTest
{
    // ==========================================
    // RÉCUPÉRATION ET ACTUALISATION
    // ==========================================

    [TestMethod]
    public async Task RecupereLeTauxLorsDuPremierAppel()
    {
        using var contexte = new ContexteTest();

        var resultat = await contexte.ObtenirAsync();

        Assert.AreEqual(
            3.67m,
            resultat.Taux.TauxAnnuelPourcent);

        Assert.AreEqual(
            1,
            contexte.Fournisseur.NombreAppels);

        Assert.IsFalse(
            resultat.ActualisationIndisponible);
    }

    [TestMethod]
    public async Task ReutiliseLeCachePendant24Heures()
    {
        using var contexte = new ContexteTest();

        await contexte.ObtenirAsync();

        contexte.Horloge.Avancer(
            TimeSpan.FromHours(23));

        var resultat = await contexte.ObtenirAsync();

        Assert.AreEqual(
            1,
            contexte.Fournisseur.NombreAppels);

        Assert.IsFalse(
            resultat.ActualisationIndisponible);
    }

    [TestMethod]
    public async Task ActualiseLeTauxApres24Heures()
    {
        using var contexte = new ContexteTest();

        await contexte.ObtenirAsync();

        contexte.Horloge.Avancer(
            TimeSpan.FromHours(24));

        contexte.Fournisseur.Taux = 3.80m;

        var resultat = await contexte.ObtenirAsync();

        Assert.AreEqual(
            2,
            contexte.Fournisseur.NombreAppels);

        Assert.AreEqual(
            3.80m,
            resultat.Taux.TauxAnnuelPourcent);

        Assert.IsFalse(
            resultat.ActualisationIndisponible);
    }

    // ==========================================
    // INDISPONIBILITÉ DE LA BCE
    // ==========================================

    [TestMethod]
    public async Task RetourneLeDernierTauxConnuEnCasDePanne()
    {
        using var contexte = new ContexteTest();

        await contexte.ObtenirAsync();

        contexte.Horloge.Avancer(
            TimeSpan.FromHours(25));

        contexte.Fournisseur.Indisponible = true;

        var resultat = await contexte.ObtenirAsync();

        Assert.AreEqual(
            3.67m,
            resultat.Taux.TauxAnnuelPourcent);

        Assert.IsTrue(
            resultat.ActualisationIndisponible);

        Assert.AreEqual(
            2,
            contexte.Fournisseur.NombreAppels);
    }

    [TestMethod]
    public async Task AttendCinqMinutesAvantDeRetenter()
    {
        using var contexte = new ContexteTest();

        await contexte.ObtenirAsync();

        contexte.Horloge.Avancer(
            TimeSpan.FromHours(25));

        contexte.Fournisseur.Indisponible = true;

        await contexte.ObtenirAsync();

        contexte.Horloge.Avancer(
            TimeSpan.FromMinutes(4));

        await contexte.ObtenirAsync();

        Assert.AreEqual(
            2,
            contexte.Fournisseur.NombreAppels);

        contexte.Horloge.Avancer(
            TimeSpan.FromMinutes(1));

        contexte.Fournisseur.Indisponible = false;

        var resultat = await contexte.ObtenirAsync();

        Assert.AreEqual(
            3,
            contexte.Fournisseur.NombreAppels);

        Assert.IsFalse(
            resultat.ActualisationIndisponible);
    }

    [TestMethod]
    public async Task SignaleUneErreurSansTauxConnu()
    {
        using var contexte = new ContexteTest();

        contexte.Fournisseur.Indisponible = true;

        await Assert.ThrowsExactlyAsync<
            TauxHypothecaireIndisponibleException>(
                () => contexte.ObtenirAsync());
    }

    [TestMethod]
    public async Task RefuseUnTauxRecupereDepuisSeptJours()
    {
        using var contexte = new ContexteTest();

        await contexte.ObtenirAsync();

        contexte.Horloge.Avancer(
            TimeSpan.FromDays(7));

        contexte.Fournisseur.Indisponible = true;

        await Assert.ThrowsExactlyAsync<
            TauxHypothecaireIndisponibleException>(
                () => contexte.ObtenirAsync());
    }

    [TestMethod]
    public async Task EviteLesAppelsRepetesSansTauxConnu()
    {
        using var contexte = new ContexteTest();

        contexte.Fournisseur.Indisponible = true;

        await Assert.ThrowsExactlyAsync<
            TauxHypothecaireIndisponibleException>(
                () => contexte.ObtenirAsync());

        await Assert.ThrowsExactlyAsync<
            TauxHypothecaireIndisponibleException>(
                () => contexte.ObtenirAsync());

        Assert.AreEqual(
            1,
            contexte.Fournisseur.NombreAppels);
    }

    // ==========================================
    // REQUÊTES SIMULTANÉES
    // ==========================================

    [TestMethod]
    public async Task EffectueUnSeulAppelPourPlusieursDemandes()
    {
        using var contexte = new ContexteTest();

        contexte.Fournisseur.Delai =
            TimeSpan.FromMilliseconds(50);

        var demandes = Enumerable.Range(0, 10)
            .Select(_ => contexte.ObtenirAsync())
            .ToArray();

        var resultats = await Task.WhenAll(demandes);

        Assert.AreEqual(
            1,
            contexte.Fournisseur.NombreAppels);

        Assert.IsTrue(
            resultats.All(resultat =>
                resultat.Taux.TauxAnnuelPourcent == 3.67m));
    }

    [TestMethod]
    public async Task RespecteLAnnulationDeLaRequete()
    {
        using var contexte = new ContexteTest();
        using var annulation = new CancellationTokenSource();

        annulation.Cancel();

        try
        {
            await contexte.ObtenirAsync(annulation.Token);

            Assert.Fail("La requête aurait dû être annulée.");
        }
        catch (OperationCanceledException)
        {
            Assert.AreEqual(
                0,
                contexte.Fournisseur.NombreAppels);
        }
    }

    // ==========================================
    // INFRASTRUCTURE DE TEST
    // ==========================================

    private sealed class ContexteTest : IDisposable
    {
        private readonly MemoryCache _memoire;

        private readonly CacheTauxHypothecaireReference _cache;

        public HorlogeTest Horloge { get; } = new();

        public FauxFournisseur Fournisseur { get; }

        public ContexteTest()
        {
            _memoire = new MemoryCache(
                new MemoryCacheOptions());

            Fournisseur = new FauxFournisseur(Horloge);

            _cache = new CacheTauxHypothecaireReference(
                _memoire,
                Horloge,
                NullLogger<CacheTauxHypothecaireReference>.Instance);
        }

        public Task<ResultatTauxHypothecaireReference> ObtenirAsync(
            CancellationToken cancellationToken = default)
        {
            return _cache.ObtenirAsync(
                Fournisseur,
                cancellationToken);
        }

        public void Dispose()
        {
            _cache.Dispose();
            _memoire.Dispose();
        }
    }

    private sealed class HorlogeTest : TimeProvider
    {
        private DateTimeOffset _maintenant = new(
            2026, 12, 13, 12, 0, 0,
            TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow()
        {
            return _maintenant;
        }

        public void Avancer(TimeSpan duree)
        {
            _maintenant = _maintenant.Add(duree);
        }
    }

    private sealed class FauxFournisseur(
        TimeProvider horloge)
        : IFournisseurTauxHypothecaireReference
    {
        public decimal Taux { get; set; } = 3.67m;

        public bool Indisponible { get; set; }

        public int NombreAppels { get; private set; }

        public TimeSpan Delai { get; set; }

        public async Task<TauxHypothecaireReference> ObtenirDernierTauxAsync(
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            NombreAppels++;

            if (Delai > TimeSpan.Zero)
            {
                await Task.Delay(
                    Delai,
                    cancellationToken);
            }

            if (Indisponible)
            {
                throw new HttpRequestException(
                    "Service BCE indisponible.");
            }

            return new TauxHypothecaireReference(
                TauxAnnuelPourcent: Taux,
                MoisReference: new DateOnly(2026, 10, 1),
                Source: "Banque centrale européenne",
                UrlSource: new Uri("https://data.ecb.europa.eu/"),
                RecupereLe: horloge.GetUtcNow(),
                FixationInitialeSuperieureAAnnees: 10);
        }
    }
}