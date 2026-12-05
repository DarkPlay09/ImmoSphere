using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Infrastructure.Services.Paiement;

namespace ImmoSphere.Infrastructure.Tests.Services;

/// <summary>Passerelle de paiement simulée (UC24, US 24.2 et 24.4) : le refus n'est honoré que si la simulation est active.</summary>
[TestClass]
public sealed class PasserelleDePaiementSimuleeTest
{
    private static readonly DemandePaiement DemandeAcceptee = new(19.99m, "SOUSCRIPTION-AGENCE-1-FORMULE-2-20261204", SimulationPaiement.Acceptation);
    private static readonly DemandePaiement DemandeRefus = DemandeAcceptee with { Simulation = SimulationPaiement.Refus };

    [TestMethod]
    public async Task ActiveSimulationShouldConfirmOrDeclineAsRequested()
    {
        var passerelle = new PasserelleDePaiementSimulee(new ConfigurationPaiementSimule { Active = true });

        Assert.IsTrue(passerelle.SimulationDeRefusDisponible);
        Assert.AreEqual(ResultatPaiement.Confirme, await passerelle.DemanderPaiementAsync(DemandeAcceptee, CancellationToken.None));
        Assert.AreEqual(ResultatPaiement.Refuse, await passerelle.DemanderPaiementAsync(DemandeRefus, CancellationToken.None));
    }

    [TestMethod]
    public async Task InactiveSimulationShouldIgnoreTheDeclineFlagAndAlwaysConfirm()
    {
        var passerelle = new PasserelleDePaiementSimulee(new ConfigurationPaiementSimule());

        Assert.IsFalse(passerelle.SimulationDeRefusDisponible);
        Assert.AreEqual(ResultatPaiement.Confirme, await passerelle.DemanderPaiementAsync(DemandeRefus, CancellationToken.None));
    }
}
