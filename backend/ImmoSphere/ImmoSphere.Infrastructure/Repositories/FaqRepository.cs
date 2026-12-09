using System.Linq.Expressions;
using ImmoSphere.Domain.Core.Faq;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Mappers;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

public class FaqRepository : IFaqRepository
{
    private readonly ApplicationDbContext _context;

    public FaqRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ResultatFaq> SearchAsync(
        string? recherche,
        string? codeCategorie,
        string? langue = null,
        CancellationToken cancellationToken = default)
    {
        string codeLangue = LanguesFaq.Normaliser(langue);

        // Filtres, compteurs, traduction (avec repli sur le français) et tri sont faits en SQL.
        var questionsTrouvees = QuestionsTrouvees(recherche, codeLangue);

        // Un seul GROUP BY donne le compteur de chaque catégorie et celui des questions sans catégorie (clé null).
        var compteurs = await questionsTrouvees
            .GroupBy(f => f.CategorieFaqId)
            .Select(g => new Compteur(g.Key, g.Count()))
            .ToListAsync(cancellationToken);

        var categories = await _context.CategoriesFaq
            .AsNoTracking()
            .OrderBy(c => c.Ordre)
            .ToListAsync(cancellationToken);

        var questions = await FiltrerParCategorie(questionsTrouvees, codeCategorie)
            // Les questions sans catégorie viennent en dernier ; à défaut d'ordre propre, l'ordre de création fait foi.
            .OrderBy(f => f.OrdreCategorie)
            .ThenBy(f => f.Id)
            .ToListAsync(cancellationToken);

        return Assembler(compteurs, categories, questions);
    }

    private static ResultatFaq Assembler(
        IReadOnlyList<Compteur> compteurs,
        IEnumerable<CategorieFaqEntity> categories,
        IEnumerable<FaqTraduite> questions)
    {
        var nombreParCategorie = compteurs
            .Where(c => c.CategorieId.HasValue)
            .ToDictionary(c => c.CategorieId!.Value, c => c.Nombre);

        return new ResultatFaq
        {
            NombreTotal = compteurs.Sum(c => c.Nombre),
            Categories = categories
                .Select(c => FaqMapper.CategorieToDomain(c, nombreParCategorie.GetValueOrDefault(c.Id)))
                .ToList(),
            Questions = questions.Select(q => new QuestionFaq
            {
                Id = q.Id,
                CodeCategorie = q.CodeCategorie,
                Question = q.Titre,
                Reponse = q.Libelle,
            }).ToList(),
        };
    }

    /// <summary>
    /// Questions publiques (avec une réponse) projetées dans la langue demandée (repli sur le français)
    /// puis filtrées sur la recherche dans cette langue.
    /// </summary>
    private IQueryable<FaqTraduite> QuestionsTrouvees(string? recherche, string codeLangue)
    {
        var requete = _context.Faqs
            .AsNoTracking()
            .Where(f => f.Libelle != null && f.Libelle.Trim() != string.Empty)
            .Select(f => new FaqTraduite
            {
                Id = f.Id,
                CategorieFaqId = f.CategorieFaqId,
                CodeCategorie = f.CategorieFaq != null ? f.CategorieFaq.Code : null,
                OrdreCategorie = f.CategorieFaq == null ? int.MaxValue : f.CategorieFaq.Ordre,
                Titre = f.Traductions
                    .Where(t => t.CodeLangue == codeLangue && t.Titre != null && t.Titre.Trim() != string.Empty)
                    .Select(t => t.Titre)
                    .FirstOrDefault() ?? f.Titre,
                Libelle = f.Traductions
                    .Where(t => t.CodeLangue == codeLangue && t.Libelle != null && t.Libelle.Trim() != string.Empty)
                    .Select(t => t.Libelle)
                    .FirstOrDefault() ?? f.Libelle!,
            });

        string terme = RechercheTexte.Normaliser(recherche);
        return terme.Length > 0 ? requete.Where(QuestionOuReponseContient(terme)) : requete;
    }

    private static IQueryable<FaqTraduite> FiltrerParCategorie(IQueryable<FaqTraduite> requete, string? codeCategorie) =>
        codeCategorie is null
            ? requete
            : requete.Where(f => f.CodeCategorie == codeCategorie);

    private static Expression<Func<FaqTraduite, bool>> QuestionOuReponseContient(string terme)
    {
        var faq = Expression.Parameter(typeof(FaqTraduite), "f");

        var corps = Expression.OrElse(
            RechercheTexte.Contient(Expression.Property(faq, nameof(FaqTraduite.Titre)), terme),
            RechercheTexte.Contient(Expression.Property(faq, nameof(FaqTraduite.Libelle)), terme));

        return Expression.Lambda<Func<FaqTraduite, bool>>(corps, faq);
    }

    /// <summary>Nombre de questions trouvées pour une catégorie (null : sans catégorie).</summary>
    private sealed record Compteur(int? CategorieId, int Nombre);

    /// <summary>Projection SQL d'une question dans la langue active (repli sur le français).</summary>
    private sealed class FaqTraduite
    {
        public int Id { get; init; }
        public int? CategorieFaqId { get; init; }
        public string? CodeCategorie { get; init; }
        public int OrdreCategorie { get; init; }
        public string Titre { get; init; } = string.Empty;
        public string Libelle { get; init; } = string.Empty;
    }
}
