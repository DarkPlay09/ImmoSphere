using ImmoSphere.Domain.Services;

namespace ImmoSphere.Domain.Tests.Services;

[TestClass]
public sealed class RichTextSanitizerTest
{
    [TestMethod]
    public void SanitizeNeutralizesScriptsHtmlTagsJavascriptSchemeAndEventHandlers()
    {
        const string payload =
            "## Titre\n\n<script>alert('xss')</script><img src=x onerror=alert(1)>Voir javascript:alert(2) et onclick=evil()";

        string? result = RichTextSanitizer.Sanitize(payload, allowColors: false);

        Assert.IsNotNull(result);
        Assert.IsFalse(result.Contains("<script", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(result.Contains("alert('xss')", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(result.Contains("<img", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(result.Contains("javascript:", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(result.Contains("onclick=", StringComparison.OrdinalIgnoreCase));
        StringAssert.Contains(result, "## Titre");
    }

    [TestMethod]
    public void SanitizePreservesAllowedColorsOnlyWhenEnabledAndStripsUnknownColors()
    {
        const string input = "{color:primary}Important{/color} et {color:neonpink}interdit{/color}";

        string? forTerms = RichTextSanitizer.Sanitize(input, allowColors: true);
        string? forAgency = RichTextSanitizer.Sanitize(input, allowColors: false);

        Assert.AreEqual("{color:primary}Important{/color} et interdit", forTerms);
        Assert.AreEqual("Important et interdit", forAgency);
    }

    [TestMethod]
    public void SanitizePreservesExistingAgencyMarkdownAndYoutubeLinks()
    {
        const string legacy =
            "## Notre agence\n\nVisitez https://immosphere.be pour en savoir plus.\n\nhttps://www.youtube.com/watch?v=dQw4w9WgXcQ";

        string? result = RichTextSanitizer.Sanitize(legacy, allowColors: false);

        Assert.AreEqual(legacy, result);
    }

    [TestMethod]
    public void SanitizePreservesBoldItalicAndNestedSafeLinksWhileBlockingInjectionsInsideFormatting()
    {
        const string safeInput =
            "## **Titre en gras**\n\n{color:primary}**Texte *important*** et **[ImmoSphere](https://immosphere.be)**{/color}";

        string? safeResult = RichTextSanitizer.Sanitize(safeInput, allowColors: true);
        Assert.AreEqual(safeInput, safeResult);

        const string malicious =
            "**<script>alert(1)</script>Gras sûr** *[cliquez](javascript:alert(2))* <img src=x onerror=alert(3)>";
        string? cleaned = RichTextSanitizer.Sanitize(malicious, allowColors: true);

        Assert.IsNotNull(cleaned);
        Assert.IsFalse(cleaned.Contains("<script", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(cleaned.Contains("javascript:", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(cleaned.Contains("onerror=", StringComparison.OrdinalIgnoreCase));
        StringAssert.Contains(cleaned, "**Gras sûr**");
        StringAssert.Contains(cleaned, "*cliquez*");
    }
}
