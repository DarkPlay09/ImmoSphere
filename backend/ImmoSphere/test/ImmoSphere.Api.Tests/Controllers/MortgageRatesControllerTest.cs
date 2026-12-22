using ImmoSphere.Api.Controllers;
using ImmoSphere.Api.Dtos.Financement;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Financement;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ImmoSphere.Api.Tests.Controllers;

[TestClass]
public sealed class MortgageRatesControllerTest
{
    private static readonly DateTimeOffset DateRecuperation =
        new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

    private static readonly TauxHypothecaireReference Taux =
        new(
            TauxAnnuelPourcent: 3.67m,
            MoisReference: new DateOnly(2026, 10, 1),
            Source: "Banque centrale européenne",
            UrlSource: new Uri("https://data.ecb.europa.eu/"),
            RecupereLe: DateRecuperation,
            FixationInitialeSuperieureAAnnees: 10);

    // ==========================================
    // TAUX DISPONIBLE
    // ==========================================

    [TestMethod]
    public async Task RetourneLeTauxDeReference()
    {
        var service = new FauxService(
            new ResultatTauxHypothecaireReference(
                Taux,
                ActualisationIndisponible: false));

        var controller = new MortgageRatesController(service);

        using var annulation = new CancellationTokenSource();

        var action = await controller.Get(annulation.Token);

        var ok = action.Result as OkObjectResult;

        Assert.IsNotNull(ok);
        Assert.AreEqual(StatusCodes.Status200OK, ok.StatusCode);

        var dto = ok.Value as MortgageRatesResponseDto;

        Assert.IsNotNull(dto);

        Assert.AreEqual(
            3.67m,
            dto.ReferenceRate.AnnualRatePercent);

        Assert.AreEqual(
            "2026-10",
            dto.ReferenceRate.ReferenceMonth);

        Assert.AreEqual(
            "Banque centrale européenne",
            dto.ReferenceRate.Source);

        Assert.AreEqual(
            Taux.UrlSource.AbsoluteUri,
            dto.ReferenceRate.SourceUrl);

        Assert.AreEqual(
            DateRecuperation,
            dto.ReferenceRate.RetrievedAt);

        Assert.AreEqual(
            10,
            dto.ReferenceRate.InitialFixationOverYears);

        Assert.IsFalse(
            dto.ReferenceRate.RefreshUnavailable);

        Assert.AreEqual(
            annulation.Token,
            service.TokenRecu);
    }

    // ==========================================
    // DERNIER TAUX CONNU
    // ==========================================

    [TestMethod]
    public async Task SignaleUneActualisationIndisponible()
    {
        var service = new FauxService(
            new ResultatTauxHypothecaireReference(
                Taux,
                ActualisationIndisponible: true));

        var controller = new MortgageRatesController(service);

        var action = await controller.Get();

        var ok = action.Result as OkObjectResult;

        Assert.IsNotNull(ok);

        var dto = ok.Value as MortgageRatesResponseDto;

        Assert.IsNotNull(dto);

        Assert.IsTrue(
            dto.ReferenceRate.RefreshUnavailable);

        Assert.AreEqual(
            3.67m,
            dto.ReferenceRate.AnnualRatePercent);
    }

    // ==========================================
    // SERVICE INDISPONIBLE
    // ==========================================

    [TestMethod]
    public async Task Retourne503SiAucunTauxNestDisponible()
    {
        var service = new FauxService(
            new TauxHypothecaireIndisponibleException());

        var controller = new MortgageRatesController(service);

        var action = await controller.Get();

        var resultat = action.Result as ObjectResult;

        Assert.IsNotNull(resultat);

        Assert.AreEqual(
            StatusCodes.Status503ServiceUnavailable,
            resultat.StatusCode);

        var erreur = resultat.Value as ApiError;

        Assert.IsNotNull(erreur);

        Assert.AreEqual(
            ApiErrorCodes.MortgageRatesUnavailable,
            erreur.Code);
    }

    // ==========================================
    // AUTORISATION
    // ==========================================

    [TestMethod]
    public void AutoriseLesUtilisateursNonAuthentifies()
    {
        Assert.IsTrue(
            Attribute.IsDefined(
                typeof(MortgageRatesController),
                typeof(AllowAnonymousAttribute)));
    }

    // ==========================================
    // INFRASTRUCTURE DE TEST
    // ==========================================

    private sealed class FauxService
        : IServiceTauxHypothecaireReference
    {
        private readonly ResultatTauxHypothecaireReference? _resultat;
        private readonly Exception? _exception;

        public CancellationToken TokenRecu { get; private set; }

        public FauxService(
            ResultatTauxHypothecaireReference resultat)
        {
            _resultat = resultat;
        }

        public FauxService(Exception exception)
        {
            _exception = exception;
        }

        public Task<ResultatTauxHypothecaireReference> ObtenirAsync(
            CancellationToken cancellationToken = default)
        {
            TokenRecu = cancellationToken;

            return _exception is null
                ? Task.FromResult(_resultat!)
                : Task.FromException<ResultatTauxHypothecaireReference>(
                    _exception);
        }
    }
}