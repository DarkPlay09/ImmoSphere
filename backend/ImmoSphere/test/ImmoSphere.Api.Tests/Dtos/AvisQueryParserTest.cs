using ImmoSphere.Api.Dtos.Avis;
using ImmoSphere.Api.Errors;
using ImmoSphere.Domain.Core.Avis;

namespace ImmoSphere.Api.Tests.Dtos;

[TestClass]
public sealed class AvisQueryParserTest
{
    [TestMethod]
    public void MissingValuesShouldUseDefaults()
    {
        bool ok = AvisQueryParser.TryParse(new AvisQuery(), out int page, out int taillePage, out ApiError? erreur);

        Assert.IsTrue(ok);
        Assert.AreEqual(PaginationAvis.PageParDefaut, page);
        Assert.AreEqual(PaginationAvis.TailleParDefaut, taillePage);
        Assert.IsNull(erreur);
    }

    [TestMethod]
    public void BlankValuesShouldUseDefaults()
    {
        bool ok = AvisQueryParser.TryParse(new AvisQuery { Page = " ", PageSize = "" }, out int page, out int taillePage, out _);

        Assert.IsTrue(ok);
        Assert.AreEqual(PaginationAvis.PageParDefaut, page);
        Assert.AreEqual(PaginationAvis.TailleParDefaut, taillePage);
    }

    [TestMethod]
    public void IntegersShouldBeParsedEvenOutOfRange()
    {
        // Les limites sont une règle métier, vérifiée par le service.
        bool ok = AvisQueryParser.TryParse(new AvisQuery { Page = " 2 ", PageSize = "-3" }, out int page, out int taillePage, out _);

        Assert.IsTrue(ok);
        Assert.AreEqual(2, page);
        Assert.AreEqual(-3, taillePage);
    }

    [TestMethod]
    [DataRow("abc")]
    [DataRow("1.5")]
    [DataRow("99999999999")]
    public void NonIntegerPageShouldReturnInvalidPage(string valeur)
    {
        bool ok = AvisQueryParser.TryParse(new AvisQuery { Page = valeur }, out _, out _, out ApiError? erreur);

        Assert.IsFalse(ok);
        Assert.AreEqual(ApiErrorCodes.InvalidPage, erreur!.Code);
    }

    [TestMethod]
    [DataRow("dix")]
    [DataRow("10e1")]
    public void NonIntegerPageSizeShouldReturnInvalidPageSize(string valeur)
    {
        bool ok = AvisQueryParser.TryParse(new AvisQuery { PageSize = valeur }, out _, out _, out ApiError? erreur);

        Assert.IsFalse(ok);
        Assert.AreEqual(ApiErrorCodes.InvalidPageSize, erreur!.Code);
    }
}
