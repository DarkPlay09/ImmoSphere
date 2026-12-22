using ImmoSphere.Domain.Core.Abonnement;
using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ImmoSphere.Infrastructure.Services.Paiement;

public enum IssueStripe { Paye, Expire, Echec }
public sealed record NotificationStripe(Guid Reference, string Session, long Centimes, IssueStripe Issue);
public enum ResultatWebhook { Accepte, Reessayer, Incoherent }

public sealed class TraitementCheckout(ApplicationDbContext db, IAbonnementPersonnelRepository particuliers,
    IAbonnementAgenceRepository agences, IGestionAgenceRepository gestion, TimeProvider horloge,
    ILogger<TraitementCheckout> journal)
{
    private sealed record Tentative(string Initiateur, bool Agence, int Compte, int Formule,
        decimal Montant, int Duree, int? Souscription, DateOnly? Fin, string? Session, string Etat);

    public async Task<ResultatWebhook> TraiterAsync(NotificationStripe n, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var lignes = await db.Database.SqlQuery<Tentative>($"""
            SELECT initiateur AS "Initiateur", agence AS "Agence", compte_id AS "Compte",
                   formule_id AS "Formule", montant AS "Montant", duree AS "Duree",
                   souscription_id AS "Souscription", date_fin_initiale AS "Fin",
                   session_stripe AS "Session", etat AS "Etat"
            FROM tentative_checkout WHERE id = {n.Reference} FOR UPDATE
            """).ToListAsync(ct);
        var t = lignes.SingleOrDefault();
        if (t is null) return ResultatWebhook.Accepte;
        if (t.Session is null) return ResultatWebhook.Reessayer;
        if (t.Session != n.Session || t.Montant * 100 != n.Centimes)
            return ResultatWebhook.Incoherent;
        if (t.Etat != "attente") return ResultatWebhook.Accepte;

        var etat = n.Issue switch
        {
            IssueStripe.Expire => "expire",
            IssueStripe.Echec => "echec",
            IssueStripe.Paye => await ActiverAsync(t, ct) ? "paye" : "a_verifier",
            _ => throw new ArgumentOutOfRangeException(nameof(n))
        };
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE tentative_checkout SET etat = {etat} WHERE id = {n.Reference}
            """, ct);
        await transaction.CommitAsync(ct);
        if (etat == "a_verifier")
            journal.LogWarning("Paiement {Reference} reçu mais droits ou souscription modifiés", n.Reference);
        return ResultatWebhook.Accepte;
    }

    private async Task<bool> ActiverAsync(Tentative t, CancellationToken ct)
    {
        if (t.Agence)
        {
            var profil = await gestion.FindGestionnaireAsync(t.Initiateur, ct);
            if (profil is not { EstGestionnaire: true } || profil.AgenceId != t.Compte) return false;
        }
        else
        {
            var profil = await particuliers.FindCompteAsync(t.Initiateur, ct);
            if (profil is null || profil.AgenceId != null || profil.UtilisateurId != t.Compte) return false;
        }

        var jour = DateOnly.FromDateTime(horloge.GetUtcNow().UtcDateTime);
        if (t.Souscription is int id && t.Fin is DateOnly fin)
        {
            var actuelle = t.Agence
                ? await agences.FindSouscriptionARenouvelerAsync(t.Compte, jour, ct)
                : await particuliers.FindSouscriptionARenouvelerAsync(t.Compte, jour, ct);
            if (actuelle is null || actuelle.Id != id || actuelle.DateFin != fin || actuelle.Formule.Id != t.Formule)
                return false;
            var nouvelleFin = RegleAbonnementAgence.AjouterPeriode(fin, t.Duree);
            return t.Agence
                ? await agences.ProlongerSouscriptionAsync(id, fin, nouvelleFin, ct)
                : await particuliers.ProlongerSouscriptionAsync(id, fin, nouvelleFin, ct);
        }

        var terme = RegleAbonnementAgence.AjouterPeriode(jour, t.Duree);
        return t.Agence
            ? await agences.CreerSouscriptionSiAucuneActiveAsync(
                new NouvelleSouscription(t.Compte, t.Initiateur, t.Formule, jour, terme), ct)
            : await particuliers.CreerSouscriptionSiAucuneActiveAsync(
                new NouvelleSouscriptionPersonnelle(t.Compte, t.Formule, jour, terme), ct);
    }
}
