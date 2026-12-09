using System.Text.Json;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Connectivity;

public sealed class RattrapageCouvertureInternet(
    BienCouvertureInternetRepository repository,
    VerificationCouvertureInternet verification)
{
    public async Task<string> CompleterBienPublieAsync(int id, CancellationToken cancellationToken)
    {
        AdresseCouvertureBien? adresse = await repository.AnnoncesACompleter(id - 1)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (adresse is null) return "Annonce déjà vérifiée ou indisponible.";

        var resultat = await CompleterAsync(adresse, cancellationToken);
        return resultat.Message;
    }

    public async Task<int> ExecuterAsync(
        bool appliquer, int limite, int apresId, TextWriter sortie, CancellationToken cancellationToken)
    {
        var annonces = repository.AnnoncesACompleter(apresId);
        int restant = await annonces.CountAsync(cancellationToken);
        await sortie.WriteLineAsync($"Annonces publiées en attente après l’ID {apresId} : {restant}.");
        List<AdresseCouvertureBien> lot = await annonces.Take(limite).ToListAsync(cancellationToken);
        if (!appliquer)
        {
            await sortie.WriteLineAsync($"Simulation. IDs du premier lot : {string.Join(", ", lot.Select(b => b.Id))}.");
            return 0;
        }

        int enregistres = 0;
        int echecs = 0;
        foreach (AdresseCouvertureBien bien in lot)
        {
            var resultat = await CompleterAsync(bien, cancellationToken);
            if (resultat.Enregistre) enregistres++;
            if (resultat.AReprendre) echecs++;
            await sortie.WriteLineAsync($"Bien {bien.Id} : {resultat.Message}");
        }

        await sortie.WriteLineAsync($"Lot terminé : {enregistres} vérification(s) enregistrée(s), {echecs} à reprendre.");
        if (lot.Count > 0)
        {
            await sortie.WriteLineAsync($"Pour poursuivre après ce lot : --after-id {lot[^1].Id}.");
        }

        return echecs == 0 ? 0 : 1;
    }

    private async Task<(bool Enregistre, bool AReprendre, string Message)> CompleterAsync(
        AdresseCouvertureBien bien, CancellationToken cancellationToken)
    {
        DateTimeOffset verifieLeUtc = DateTimeOffset.UtcNow;
        IReadOnlyList<FixedInternetCoverage>? couverture;
        try
        {
            couverture = await verification.VerifierAsync(bien.Rue, bien.Numero, bien.CodePostal, bien.Boite,
                bien.Latitude, bien.Longitude, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException
            || exception is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return (false, true, "service de couverture indisponible, à reprendre.");
        }

        if (couverture is null) return (false, true, "adresse introuvable, à reprendre.");

        bool enregistre = await repository.CompleterAnnoncePublieeAsync(bien, couverture, verifieLeUtc, cancellationToken);
        return enregistre
            ? (true, false, $"{couverture.Count} réseau(x) détecté(s).")
            : (false, false, "annonce modifiée ou déjà vérifiée.");
    }
}
