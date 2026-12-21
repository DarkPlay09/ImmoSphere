using ImmoSphere.Domain.Core.Agence;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Domain.Services.Interfaces;
using ImmoSphere.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Services.Paiement;

public sealed class PasserelleStripe(ApplicationDbContext db, StripeCheckoutTest stripe) : IPasserelleDePaiement
{
    public bool SimulationDeRefusDisponible => false;

    public async Task<ResultatPaiement> DemanderPaiementAsync(DemandePaiement demande, CancellationToken token)
    {
        var c = demande.Checkout ?? throw new FormuleNonSouscriptibleException();
        var f = c.Formule;
        if (f.Prix != demande.Montant || demande.Montant <= 0 || demande.Montant > 999999.99m
            || f.DureeJours is not > 0 || decimal.Round(demande.Montant, 2) != demande.Montant
            || !(RegleAbonnementAgence.EstFormuleProposee(f.Nom)
                || (c.SouscriptionId.HasValue && RegleAbonnementAgence.EstFormulePremium(f.Nom))))
            throw new FormuleNonSouscriptibleException();

        try
        {
            stripe.VerifierConfiguration();
            // L'index partiel garantit une seule tentative ouverte, même avec deux requêtes simultanées.
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO tentative_checkout
                    (id, initiateur, agence, compte_id, formule_id, montant, duree, souscription_id, date_fin_initiale)
                VALUES ({Guid.NewGuid()}, {c.IdentityUserId}, {c.Agence}, {c.CompteId}, {f.Id},
                        {demande.Montant}, {f.DureeJours.Value}, {c.SouscriptionId}, {c.DateFinInitiale})
                ON CONFLICT (agence, compte_id) WHERE etat = 'attente' DO NOTHING
                """, token);

            // Ne jamais rejouer une clé au-delà de la fenêtre d'idempotence de Stripe.
            var id = await db.Database.SqlQuery<Guid>($"""
                SELECT id AS "Value" FROM tentative_checkout
                WHERE agence = {c.Agence} AND compte_id = {c.CompteId} AND etat = 'attente'
                  AND initiateur = {c.IdentityUserId} AND formule_id = {f.Id}
                  AND montant = {demande.Montant} AND duree = {f.DureeJours.Value}
                  AND souscription_id IS NOT DISTINCT FROM CAST({c.SouscriptionId} AS integer)
                  AND date_fin_initiale IS NOT DISTINCT FROM CAST({c.DateFinInitiale} AS date)
                  AND cree_le > now() - interval '23 hours'
                """).SingleOrDefaultAsync(token);
            if (id == Guid.Empty) throw new CheckoutConcurrentException();

            var session = await stripe.CreerAsync(id, f, c.Agence, token);
            int lignes = await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE tentative_checkout SET session_stripe = {session.Id}
                WHERE id = {id} AND etat = 'attente'
                  AND (session_stripe IS NULL OR session_stripe = {session.Id})
                """, token);
            if (lignes != 1) throw new CheckoutConcurrentException();

            // Interrompre le parcours synchrone avant toute création ou prolongation de droits.
            throw new PaiementEnAttenteException(session.Url);
        }
        catch (Exception ex) when (!token.IsCancellationRequested &&
            ex is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException
                or InvalidOperationException or KeyNotFoundException or System.Data.Common.DbException)
        {
            throw new CheckoutIndisponibleException(ex);
        }
    }
}
