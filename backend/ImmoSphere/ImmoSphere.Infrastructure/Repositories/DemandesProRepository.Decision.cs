using System.Data;
using ImmoSphere.Domain.Exceptions;
using ImmoSphere.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using ImmoSphere.Domain.Core.Admin;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>Détail, justificatifs et décision d'une demande professionnelle (UC 39, US 39.2).</summary>
public sealed partial class DemandesProRepository
{
    public async Task<DemandeProDetail?> GetDetailAsync(
        ReferenceDemandePro reference,
        CancellationToken cancellationToken = default)
    {
        var decision = await TrouverDecisionAsync(reference, cancellationToken);
        var demande = reference.Type == TypeDemandePro.CreationAgence
            ? await LireAgenceAsync(reference, cancellationToken)
            : await LireNotaireAsync(reference, cancellationToken);

        if (demande is null && decision is null)
        {
            return null;
        }

        var justificatifs = await JustificatifsDe(reference)
            .OrderBy(j => j.Id)
            .Select(j => new JustificatifDemandePro(j.Id, j.NomFichier, j.TypeContenu, j.Taille))
            .ToListAsync(cancellationToken);

        var resume = demande?.Resume ?? ResumeDepuisDecision(reference, decision!);
        if (decision is not null)
        {
            resume = resume with { Statut = ToStatut(decision.Statut) };
        }

        return new DemandeProDetail(
            resume,
            demande?.Email ?? decision?.Demandeur?.IdentityUser.Email,
            demande?.Telephone ?? decision?.Demandeur?.Telephone,
            demande?.Description,
            demande?.NumeroBce,
            justificatifs,
            decision is null ? null : ToDecision(decision));
    }

    public async Task<FichierJustificatif?> GetJustificatifAsync(
        ReferenceDemandePro reference,
        int justificatifId,
        CancellationToken cancellationToken = default) =>
        await JustificatifsDe(reference)
            .Where(j => j.Id == justificatifId)
            .Select(j => new FichierJustificatif(j.NomFichier, j.TypeContenu, j.Contenu))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<SortieDecisionDemandePro> DeciderAsync(
        ReferenceDemandePro reference,
        int adminId,
        DecisionDemandePro decision,
        CancellationToken cancellationToken = default)
    {
        await using var tx = _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;

        var existante = await TrouverDecisionAsync(reference, cancellationToken);
        if (existante is not null)
        {
            return DejaTraitee(existante);
        }

        var demandeur = reference.Type == TypeDemandePro.CreationAgence
            ? await AppliquerDecisionAgenceAsync(reference, decision.Statut, cancellationToken)
            : await AppliquerDecisionNotaireAsync(reference, decision.Statut, cancellationToken);
        if (demandeur is null)
        {
            return new SortieDecisionDemandePro(ResultatDecisionDemandePro.DemandeIntrouvable, null, null, null, null);
        }

        _db.DecisionsDemandesPro.Add(new DecisionDemandeProEntity
        {
            TypeDemande = ReglesDemandesPro.CodeType(reference.Type),
            Reference = reference.Reference,
            DemandeurId = demandeur.Utilisateur?.Id,
            EntiteNom = demandeur.EntiteNom,
            Localite = demandeur.Localite,
            CodePostal = demandeur.CodePostal,
            DateDemandeUtc = demandeur.DateDemande,
            Statut = ToStatutStocke(decision.Statut),
            Motif = decision.Motif,
            DateDecisionUtc = decision.DateDecisionUtc.UtcDateTime,
            AdminId = adminId,
        });

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (
            ex is DbUpdateConcurrencyException || ModerationAvisHelper.EstConflitConcurrencePostgres(ex))
        {
            // Un autre administrateur a décidé entre la lecture et l'écriture (index unique ou jeton de concurrence).
            if (tx is not null) await tx.RollbackAsync(cancellationToken);
            _db.ChangeTracker.Clear();
            return DejaTraitee(await TrouverDecisionAsync(reference, cancellationToken));
        }

        return new SortieDecisionDemandePro(
            ResultatDecisionDemandePro.Enregistree,
            decision,
            demandeur.Utilisateur?.IdentityUser.Email,
            demandeur.Utilisateur?.Prenom,
            demandeur.EntiteNom);
    }

    private async Task<DemandeurDecision?> AppliquerDecisionAgenceAsync(
        ReferenceDemandePro reference,
        StatutDemandePro statut,
        CancellationToken cancellationToken)
    {
        int id = int.Parse(reference.Reference);
        var demande = await _db.DemandesCreationAgence
            .Include(d => d.Utilisateur).ThenInclude(u => u!.IdentityUser)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        if (demande is null) return null;

        // Les anciennes fiches de démonstration UC39 ne sont pas des dépôts UC28.
        if (statut == StatutDemandePro.Acceptee && demande.ConditionsAccepteesUtc != null)
            await CreerAgenceAsync(demande, cancellationToken);

        return new DemandeurDecision(demande.Utilisateur, demande.Nom, demande.Localite, demande.CodePostal, demande.DateDemandeUtc);
    }

    private async Task CreerAgenceAsync(DemandeCreationAgenceEntity demande, CancellationToken ct)
    {
        var agent = demande.Utilisateur;
        var bce = demande.NumeroBce;
        if (agent is null || agent.AgenceId != null || string.IsNullOrEmpty(bce)
            || await _db.AgencesAdministrateurs.AnyAsync(a => a.UtilisateurId == agent.Id, ct)
            || await _db.Agences.AnyAsync(a => a.Bce != null &&
                a.Bce.ToUpper().Replace("BE", "").Replace(".", "").Replace(" ", "").Replace("-", "") == bce, ct))
            throw new CreationAgenceImpossibleException();

        var roles = await (from ur in _db.UserRoles
                           join role in _db.Roles on ur.RoleId equals role.Id
                           where ur.UserId == agent.IdentityUserId
                           select role.Name).ToListAsync(ct);
        if (!roles.Contains(RoleNames.AgentGestionnaire))
        {
            if (!roles.Contains(RoleNames.AgentImmobilier)) throw new CreationAgenceImpossibleException();
            var roleId = await _db.Roles.Where(r => r.Name == RoleNames.AgentGestionnaire)
                .Select(r => r.Id).SingleAsync(ct);
            _db.UserRoles.Add(new IdentityUserRole<string> { UserId = agent.IdentityUserId, RoleId = roleId });
        }

        var agence = new AgenceEntity
        {
            Nom = demande.Nom,
            Description = demande.Description,
            Bce = bce,
            Rue = demande.Rue,
            Numero = demande.Numero,
            CodePostal = demande.CodePostal,
            Localite = demande.Localite,
            Mail = demande.Email,
            NumeroTel = demande.Telephone
        };
        agent.Agence = agence;
        agent.NumeroEntreprise = bce;
        _db.AgencesAdministrateurs.Add(new AgenceAdministrateurEntity { Agence = agence, Utilisateur = agent });
    }

    /// <summary>Accepter rend le notaire vérifié ; refuser clôt sa demande (comme le flux de vérification existant).</summary>
    private async Task<DemandeurDecision?> AppliquerDecisionNotaireAsync(
        ReferenceDemandePro reference,
        StatutDemandePro statut,
        CancellationToken cancellationToken)
    {
        var guid = Guid.Parse(reference.Reference);
        var notaire = await _db.Notaries
            .Include(n => n.User).ThenInclude(u => u.IdentityUser)
            .FirstOrDefaultAsync(n => n.VerificationRequestId == guid && !n.IsVerified, cancellationToken);
        if (notaire is null)
        {
            return null;
        }

        notaire.IsVerified = statut == StatutDemandePro.Acceptee;
        notaire.VerificationRequestId = null;
        return new DemandeurDecision(notaire.User, notaire.User.Nom, notaire.City, notaire.PostalCode, null);
    }

    private async Task<DemandeLue?> LireAgenceAsync(ReferenceDemandePro reference, CancellationToken cancellationToken)
    {
        int id = int.Parse(reference.Reference);
        var row = await _db.DemandesCreationAgence.AsNoTracking()
            .Where(d => d.Id == id)
            .Select(d => new
            {
                Prenom = d.Utilisateur != null ? d.Utilisateur.Prenom : string.Empty,
                NomUtilisateur = d.Utilisateur != null ? d.Utilisateur.Nom : string.Empty,
                d.Nom,
                d.Localite,
                d.CodePostal,
                d.DateDemandeUtc,
                EmailUtilisateur = d.Utilisateur != null ? d.Utilisateur.IdentityUser.Email : null,
                TelephoneUtilisateur = d.Utilisateur != null ? d.Utilisateur.Telephone : null,
                d.Email,
                d.Telephone,
                d.Rue,
                d.Numero,
                d.Description,
                d.NumeroBce,
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return null;
        }

        string? description = FormatAgenceDescription(row.Rue, row.Numero, row.Email, row.Telephone, row.Description);
        DateTimeOffset? dateDemande = row.DateDemandeUtc is DateTime dt
            ? new DateTimeOffset(DateTime.SpecifyKind(dt, DateTimeKind.Utc))
            : null;

        return new DemandeLue(
            new DemandeProResume(
                TypeDemandePro.CreationAgence,
                reference.Reference,
                row.Prenom,
                row.NomUtilisateur,
                row.Nom,
                row.Localite,
                row.CodePostal,
                dateDemande,
                StatutDemandePro.EnAttente),
            row.Email ?? row.EmailUtilisateur,
            row.Telephone ?? row.TelephoneUtilisateur,
            description,
            row.NumeroBce);
    }

    private static string? FormatAgenceDescription(
        string? rue,
        string? numero,
        string? email,
        string? telephone,
        string? description)
    {
        if (string.IsNullOrWhiteSpace(rue))
        {
            return description;
        }

        var parts = new List<string>(3);
        string adresse = string.Join(' ', new[] { rue.Trim(), numero?.Trim() }.Where(s => !string.IsNullOrWhiteSpace(s)));
        if (!string.IsNullOrWhiteSpace(adresse)) parts.Add(adresse);
        if (!string.IsNullOrWhiteSpace(email)) parts.Add(email.Trim());
        if (!string.IsNullOrWhiteSpace(telephone)) parts.Add(telephone.Trim());

        return parts.Count > 0 ? string.Join(" · ", parts) : description;
    }

    private async Task<DemandeLue?> LireNotaireAsync(ReferenceDemandePro reference, CancellationToken cancellationToken)
    {
        var guid = Guid.Parse(reference.Reference);
        return await _db.Notaries.AsNoTracking()
            .Where(n => n.VerificationRequestId == guid && !n.IsVerified)
            .Select(n => new DemandeLue(
                new DemandeProResume(
                    TypeDemandePro.VerificationNotaire,
                    reference.Reference,
                    n.User.Prenom,
                    n.User.Nom,
                    n.User.Nom,
                    n.City,
                    n.PostalCode,
                    null,
                    StatutDemandePro.EnAttente),
                n.User.IdentityUser.Email,
                n.User.Telephone ?? n.User.IdentityUser.PhoneNumber,
                n.Description,
                null))
            .FirstOrDefaultAsync(cancellationToken);
    }

    private Task<DecisionDemandeProEntity?> TrouverDecisionAsync(
        ReferenceDemandePro reference,
        CancellationToken cancellationToken)
    {
        string type = ReglesDemandesPro.CodeType(reference.Type);
        return _db.DecisionsDemandesPro.AsNoTracking()
            .Include(d => d.Demandeur).ThenInclude(u => u!.IdentityUser)
            .FirstOrDefaultAsync(d => d.TypeDemande == type && d.Reference == reference.Reference, cancellationToken);
    }

    private IQueryable<JustificatifDemandeProEntity> JustificatifsDe(ReferenceDemandePro reference)
    {
        string type = ReglesDemandesPro.CodeType(reference.Type);
        return _db.JustificatifsDemandesPro.AsNoTracking()
            .Where(j => j.TypeDemande == type && j.Reference == reference.Reference);
    }

    private static DemandeProResume ResumeDepuisDecision(ReferenceDemandePro reference, DecisionDemandeProEntity decision) => new(
        reference.Type,
        reference.Reference,
        decision.Demandeur?.Prenom ?? string.Empty,
        decision.Demandeur?.Nom ?? string.Empty,
        decision.EntiteNom,
        decision.Localite,
        decision.CodePostal,
        decision.DateDemandeUtc is null ? null : ToUtcOffset(decision.DateDemandeUtc.Value),
        ToStatut(decision.Statut));

    private static SortieDecisionDemandePro DejaTraitee(DecisionDemandeProEntity? decision) => new(
        ResultatDecisionDemandePro.DejaTraitee,
        decision is null ? null : ToDecision(decision),
        null,
        null,
        null);

    private static DecisionDemandePro ToDecision(DecisionDemandeProEntity decision) => new(
        ToStatut(decision.Statut),
        decision.Motif,
        ToUtcOffset(decision.DateDecisionUtc));

    private sealed record DemandeurDecision(
        UtilisateurEntity? Utilisateur,
        string EntiteNom,
        string? Localite,
        string? CodePostal,
        DateTime? DateDemande);

    private sealed record DemandeLue(
        DemandeProResume Resume,
        string? Email,
        string? Telephone,
        string? Description,
        string? NumeroBce);
}
