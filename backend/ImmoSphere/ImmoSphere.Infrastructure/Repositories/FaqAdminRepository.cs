using ImmoSphere.Domain.Core.Faq;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

/// <summary>
/// Administration de la FAQ (UC 38) avec le modèle du lot B : le français reste dans <c>faq.titre</c> et
/// <c>faq.libelle</c> (repli de la FAQ publique), les autres langues dans <c>faq_traduction</c>.
/// </summary>
public sealed class FaqAdminRepository : IFaqAdminRepository
{
    private readonly ApplicationDbContext _db;

    public FaqAdminRepository(ApplicationDbContext db) => _db = db;

    public async Task<PageQuestionsFaqAdmin> ListAsync(
        RechercheFaqAdmin recherche,
        CancellationToken cancellationToken = default)
    {
        var categories = await _db.CategoriesFaq.AsNoTracking()
            .OrderBy(c => c.Ordre)
            .Select(c => c.Code)
            .ToListAsync(cancellationToken);

        var source = _db.Faqs.AsNoTracking();
        if (recherche.CodeCategorie is not null)
        {
            source = source.Where(f => f.CategorieFaq != null && f.CategorieFaq.Code == recherche.CodeCategorie);
        }

        if (!string.IsNullOrEmpty(recherche.Texte))
        {
            string motif = recherche.Texte.ToLower();
            source = source.Where(f => f.Titre.ToLower().Contains(motif)
                || (f.Libelle != null && f.Libelle.ToLower().Contains(motif))
                || f.Traductions.Any(t => t.Titre.ToLower().Contains(motif)
                    || (t.Libelle != null && t.Libelle.ToLower().Contains(motif))));
        }

        int total = await source.CountAsync(cancellationToken);
        int totalPages = total == 0 ? 1 : (int)Math.Ceiling(total / (double)recherche.TaillePage);
        var lignes = await source
            .OrderBy(f => f.CategorieFaq == null ? int.MaxValue : f.CategorieFaq.Ordre)
            .ThenBy(f => f.Id)
            .Skip((recherche.Page - 1) * recherche.TaillePage)
            .Take(recherche.TaillePage)
            .Select(f => new
            {
                f.Id,
                CodeCategorie = f.CategorieFaq != null ? f.CategorieFaq.Code : null,
                f.Titre,
                f.Libelle,
                Traductions = f.Traductions.Select(t => new { t.CodeLangue, t.Titre, t.Libelle }).ToList(),
            })
            .ToListAsync(cancellationToken);

        var elements = lignes.Select(l => new QuestionFaqAdmin(
            l.Id,
            l.CodeCategorie,
            AssemblerTextes(l.Titre, l.Libelle, l.Traductions.Select(t => (t.CodeLangue, t.Titre, t.Libelle))))).ToList();

        return new PageQuestionsFaqAdmin(elements, total, recherche.Page, recherche.TaillePage, totalPages, categories);
    }

    public Task<bool> CategorieExisteAsync(string codeCategorie, CancellationToken cancellationToken = default) =>
        _db.CategoriesFaq.AnyAsync(c => c.Code == codeCategorie, cancellationToken);

    public async Task<QuestionFaqAdmin> CreerAsync(
        int adminId,
        SaisieQuestionFaq saisie,
        CancellationToken cancellationToken = default)
    {
        var faq = new FaqEntity { UtilisateurId = adminId };
        await AppliquerAsync(faq, saisie, cancellationToken);
        _db.Faqs.Add(faq);
        await _db.SaveChangesAsync(cancellationToken);
        return ToQuestion(faq, saisie.CodeCategorie);
    }

    public async Task<QuestionFaqAdmin?> ModifierAsync(
        int id,
        SaisieQuestionFaq saisie,
        CancellationToken cancellationToken = default)
    {
        var faq = await _db.Faqs.Include(f => f.Traductions).FirstOrDefaultAsync(f => f.Id == id, cancellationToken);
        if (faq is null)
        {
            return null;
        }

        await AppliquerAsync(faq, saisie, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        return ToQuestion(faq, saisie.CodeCategorie);
    }

    public async Task<bool> SupprimerAsync(int id, CancellationToken cancellationToken = default)
    {
        // Suppression conditionnelle : un double retrait ne supprime rien et renvoie false.
        if (!_db.Database.IsRelational())
        {
            var faq = await _db.Faqs.FirstOrDefaultAsync(f => f.Id == id, cancellationToken);
            if (faq is null) return false;
            _db.Faqs.Remove(faq);
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }

        return await _db.Faqs.Where(f => f.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
    }

    private async Task AppliquerAsync(FaqEntity faq, SaisieQuestionFaq saisie, CancellationToken cancellationToken)
    {
        var francais = saisie.Textes[LanguesFaq.Francais];
        faq.Titre = francais.Question;
        faq.Libelle = francais.Reponse;
        faq.CategorieFaqId = saisie.CodeCategorie is null
            ? null
            : await _db.CategoriesFaq.Where(c => c.Code == saisie.CodeCategorie).Select(c => (int?)c.Id)
                .FirstOrDefaultAsync(cancellationToken);

        // Le français vit dans faq : une ancienne ligne fr de faq_traduction masquerait la saisie.
        foreach (var traduction in faq.Traductions
                     .Where(t => t.CodeLangue == LanguesFaq.Francais || !saisie.Textes.ContainsKey(t.CodeLangue))
                     .ToList())
        {
            faq.Traductions.Remove(traduction);
            _db.TraductionsFaq.Remove(traduction);
        }

        foreach (var (langue, texte) in saisie.Textes.Where(t => t.Key != LanguesFaq.Francais))
        {
            var existante = faq.Traductions.FirstOrDefault(t => t.CodeLangue == langue);
            if (existante is null)
            {
                faq.Traductions.Add(new FaqTraductionEntity { CodeLangue = langue, Titre = texte.Question, Libelle = texte.Reponse });
            }
            else
            {
                existante.Titre = texte.Question;
                existante.Libelle = texte.Reponse;
            }
        }
    }

    private static QuestionFaqAdmin ToQuestion(FaqEntity faq, string? codeCategorie) => new(
        faq.Id,
        codeCategorie,
        AssemblerTextes(faq.Titre, faq.Libelle, faq.Traductions.Select(t => (t.CodeLangue, t.Titre, t.Libelle))));

    /// <summary>Une ligne fr de faq_traduction, si elle existe encore, prime comme dans la FAQ publique.</summary>
    private static IReadOnlyDictionary<string, TexteFaq> AssemblerTextes(
        string titreFr,
        string? libelleFr,
        IEnumerable<(string CodeLangue, string Titre, string? Libelle)> traductions)
    {
        var textes = new Dictionary<string, TexteFaq>
        {
            [LanguesFaq.Francais] = new(titreFr, libelleFr ?? string.Empty),
        };

        foreach (var (langue, titre, libelle) in traductions)
        {
            textes[langue] = new TexteFaq(titre, libelle ?? string.Empty);
        }

        return textes;
    }
}
