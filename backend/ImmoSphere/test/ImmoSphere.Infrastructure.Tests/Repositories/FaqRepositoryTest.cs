using ImmoSphere.Domain.Core.Faq;
using ImmoSphere.Infrastructure.Persistence;
using ImmoSphere.Infrastructure.Persistence.Entities;
using ImmoSphere.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ImmoSphere.Infrastructure.Tests.Repositories;

[TestClass]
public sealed class FaqRepositoryTest
{
    [TestMethod]
    public async Task SearchShouldReturnRequestedLanguageAndFallbackToFrenchWhenTranslationMissing()
    {
        await using var context = await CreateSeededContextAsync();
        var repository = new FaqRepository(context);

        ResultatFaq resultatEn = await repository.SearchAsync(null, null, "en");

        Assert.AreEqual(2, resultatEn.NombreTotal);
        Assert.AreEqual("How do I create an account?", resultatEn.Questions[0].Question);
        Assert.AreEqual("Click Sign in and confirm your email.", resultatEn.Questions[0].Reponse);
        // La seconde question n'a pas de traduction anglaise : repli sur le français.
        Assert.AreEqual("Comment contacter une agence ?", resultatEn.Questions[1].Question);
        Assert.AreEqual("Ouvrez la fiche de l'agence.", resultatEn.Questions[1].Reponse);
    }

    [TestMethod]
    public async Task SearchShouldFilterInActiveLanguageIgnoringCaseAndAccents()
    {
        await using var context = await CreateSeededContextAsync();
        var repository = new FaqRepository(context);

        // Recherche en allemand avec accent/ß normalisé (« strasse » / « uber ») sur le texte traduit.
        ResultatFaq resultatDe = await repository.SearchAsync("konto", null, "de");
        Assert.AreEqual(1, resultatDe.NombreTotal);
        Assert.AreEqual(1, resultatDe.Questions.Single().Id);
        Assert.AreEqual("Wie erstelle ich ein Konto?", resultatDe.Questions.Single().Question);
        Assert.AreEqual(1, resultatDe.Categories.Single(c => c.Code == "account").NombreQuestions);
        Assert.AreEqual(0, resultatDe.Categories.Single(c => c.Code == "notariesReviews").NombreQuestions);

        // Un mot uniquement présent dans la version française ne doit pas correspondre en allemand
        // quand la question est traduite.
        ResultatFaq pasDeMatchFr = await repository.SearchAsync("creer", null, "de");
        Assert.AreEqual(0, pasDeMatchFr.NombreTotal);
    }

    [TestMethod]
    public async Task SearchShouldExcludeUnansweredQuestionsEvenWithTranslations()
    {
        await using var context = await CreateSeededContextAsync();
        context.Faqs.Add(new FaqEntity
        {
            Id = 3,
            Titre = "Question sans réponse ?",
            Libelle = null,
            CategorieFaqId = 1,
            Traductions =
            [
                new FaqTraductionEntity
                {
                    CodeLangue = LanguesFaq.Anglais,
                    Titre = "Unanswered question?",
                    Libelle = "Draft translation",
                },
            ],
        });
        await context.SaveChangesAsync();

        ResultatFaq resultat = await new FaqRepository(context).SearchAsync(null, null, "en");

        Assert.AreEqual(2, resultat.NombreTotal);
        Assert.IsFalse(resultat.Questions.Any(q => q.Id == 3));
    }

    private static async Task<ApplicationDbContext> CreateSeededContextAsync()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new ApplicationDbContext(options);

        context.CategoriesFaq.AddRange(
            new CategorieFaqEntity { Id = 1, Code = "account", Ordre = 1 },
            new CategorieFaqEntity { Id = 5, Code = "notariesReviews", Ordre = 5 });

        context.Faqs.AddRange(
            new FaqEntity
            {
                Id = 1,
                Titre = "Comment créer un compte ?",
                Libelle = "Cliquez sur Se connecter et confirmez votre e-mail.",
                CategorieFaqId = 1,
                Traductions =
                [
                    new FaqTraductionEntity
                    {
                        CodeLangue = LanguesFaq.Anglais,
                        Titre = "How do I create an account?",
                        Libelle = "Click Sign in and confirm your email.",
                    },
                    new FaqTraductionEntity
                    {
                        CodeLangue = LanguesFaq.Allemand,
                        Titre = "Wie erstelle ich ein Konto?",
                        Libelle = "Klicken Sie auf Anmelden und bestätigen Sie Ihre E-Mail.",
                    },
                    new FaqTraductionEntity
                    {
                        CodeLangue = LanguesFaq.Neerlandais,
                        Titre = "Hoe maak ik een account aan?",
                        Libelle = "Klik op Aanmelden en bevestig uw e-mail.",
                    },
                ],
            },
            new FaqEntity
            {
                Id = 2,
                Titre = "Comment contacter une agence ?",
                Libelle = "Ouvrez la fiche de l'agence.",
                CategorieFaqId = 5,
            });

        await context.SaveChangesAsync();
        return context;
    }
}
