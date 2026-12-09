using System.Linq.Expressions;
using System.Reflection;
using ImmoSphere.Domain.Core.Faq;
using ImmoSphere.Domain.Repository;
using ImmoSphere.Infrastructure.Mappers;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Repositories;

public class FaqRepository : IFaqRepository
{
    private static readonly MethodInfo ContientEnMemoire =
        typeof(RechercheTexte).GetMethod(nameof(RechercheTexte.ContientEnMemoire), [typeof(string), typeof(string)])!;

    private static readonly MethodInfo EnumerableAny = typeof(Enumerable)
        .GetMethods()
        .Single(m => m.Name == nameof(Enumerable.Any) && m.GetParameters().Length == 2)
        .MakeGenericMethod(typeof(FaqTraductionEntity));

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
            .Select(f => new FaqTraduite
            {
                Id = f.Id,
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
            })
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

    /// <summary>Questions publiques (avec une réponse) correspondant à la recherche dans la langue active.</summary>
    private IQueryable<FaqEntity> QuestionsTrouvees(string? recherche, string codeLangue)
    {
        var requete = _context.Faqs
            .AsNoTracking()
            .Where(f => f.Libelle != null && f.Libelle.Trim() != string.Empty);

        string terme = RechercheTexte.Normaliser(recherche);
        if (terme.Length == 0)
        {
            return requete;
        }

        // En base relationnelle (PostgreSQL), le filtre est entièrement traduit en SQL ;
        // EF InMemory (tests) ne supporte pas les 29 Replace imbriqués (explosion du visiteur de nullité).
        bool enSql = _context.Database.IsRelational();
        return requete.Where(QuestionOuReponseContient(terme, codeLangue, enSql));
    }

    private static IQueryable<FaqEntity> FiltrerParCategorie(IQueryable<FaqEntity> requete, string? codeCategorie) =>
        codeCategorie is null
            ? requete
            : requete.Where(f => f.CategorieFaq != null && f.CategorieFaq.Code == codeCategorie);

    private static Expression<Func<FaqEntity, bool>> QuestionOuReponseContient(string terme, string codeLangue, bool enSql)
    {
        var faq = Expression.Parameter(typeof(FaqEntity), "f");

        var corps = Expression.OrElse(
            ChampTraduitOuRepliContient(faq, nameof(FaqTraductionEntity.Titre), nameof(FaqEntity.Titre), codeLangue, terme, enSql),
            ChampTraduitOuRepliContient(faq, nameof(FaqTraductionEntity.Libelle), nameof(FaqEntity.Libelle), codeLangue, terme, enSql));

        return Expression.Lambda<Func<FaqEntity, bool>>(corps, faq);
    }

    /// <summary>
    /// Filtre sur la traduction dans <paramref name="codeLangue"/> si elle est renseignée,
    /// sinon sur la colonne française de repli.
    /// </summary>
    private static Expression ChampTraduitOuRepliContient(
        ParameterExpression faq,
        string proprieteTraduction,
        string proprieteRepli,
        string codeLangue,
        string terme,
        bool enSql)
    {
        var traductions = Expression.Property(faq, nameof(FaqEntity.Traductions));
        var t = Expression.Parameter(typeof(FaqTraductionEntity), "t");
        var champTraduit = Expression.Property(t, proprieteTraduction);

        var estLangueAvecTexte = Expression.AndAlso(
            Expression.Equal(Expression.Property(t, nameof(FaqTraductionEntity.CodeLangue)), Expression.Constant(codeLangue)),
            Expression.AndAlso(
                Expression.NotEqual(champTraduit, Expression.Constant(null, typeof(string))),
                Expression.NotEqual(
                    Expression.Call(champTraduit, nameof(string.Trim), Type.EmptyTypes),
                    Expression.Constant(string.Empty))));

        var aTraduction = Expression.Call(
            EnumerableAny,
            traductions,
            Expression.Lambda<Func<FaqTraductionEntity, bool>>(estLangueAvecTexte, t));

        var traductionCorrespond = Expression.Call(
            EnumerableAny,
            traductions,
            Expression.Lambda<Func<FaqTraductionEntity, bool>>(
                Expression.AndAlso(estLangueAvecTexte, ContientTexte(champTraduit, terme, enSql)),
                t));

        var repliCorrespond = Expression.AndAlso(
            Expression.Not(aTraduction),
            ContientTexte(Expression.Property(faq, proprieteRepli), terme, enSql));

        return Expression.OrElse(traductionCorrespond, repliCorrespond);
    }

    private static Expression ContientTexte(Expression champ, string terme, bool enSql) =>
        enSql
            ? RechercheTexte.Contient(champ, terme)
            : Expression.Call(ContientEnMemoire, champ, Expression.Constant(terme));

    /// <summary>Nombre de questions trouvées pour une catégorie (null : sans catégorie).</summary>
    private sealed record Compteur(int? CategorieId, int Nombre);

    /// <summary>Projection SQL d'une question dans la langue active (repli sur le français).</summary>
    private sealed class FaqTraduite
    {
        public int Id { get; init; }
        public string? CodeCategorie { get; init; }
        public int OrdreCategorie { get; init; }
        public string Titre { get; init; } = string.Empty;
        public string Libelle { get; init; } = string.Empty;
    }
}
