using System.Globalization;
using System.Xml.Linq;
using MASS4.Localization.Formatting.Formatters;

namespace MASS4.Localization.Tests.MetadataGenerator;

/// <summary>Per-language CLDR 48.1 categories and selections for the languages translators rely on.</summary>
public class PluralCategoryTests
{
    const string AllCategories =
        "{n, %KEYWORD%, zero {zero} one {one} two {two} few {few} many {many} other {other}}";

    /// <summary>Cardinal category sets: expectation, public API and the pinned plurals.xml agree.</summary>
    [Theory]
    [InlineData("en", "one,other")]
    [InlineData("en-US", "one,other")]
    [InlineData("es", "one,many,other")]
    [InlineData("es-MX", "one,many,other")]
    [InlineData("pt", "one,many,other")]
    [InlineData("pt-BR", "one,many,other")]
    [InlineData("pt-PT", "one,many,other")]
    [InlineData("pt_PT", "one,many,other")]
    [InlineData("zh", "other")]
    [InlineData("zh-Hans", "other")]
    [InlineData("zh-Hant", "other")]
    [InlineData("zh-CN", "other")]
    [InlineData("zh-Hans-CN", "other")]
    [InlineData("ja", "other")]
    [InlineData("ja-JP", "other")]
    [InlineData("ko", "other")]
    [InlineData("ko-KR", "other")]
    public void CardinalCategoriesMatchPinnedCldr(string locale, string expected)
    {
        var expectedList = expected.Split(',');
        Assert.Equal(expectedList, PinnedCategories("cardinal", locale));
        Assert.Equal(expectedList, PluralFormatter.PluralCategories(locale));
    }

    /// <summary>Ordinal category sets: only English distinguishes them; es, pt, zh, ja and ko use other.</summary>
    [Theory]
    [InlineData("en", "one,two,few,other")]
    [InlineData("en-GB", "one,two,few,other")]
    [InlineData("es", "other")]
    [InlineData("es-MX", "other")]
    [InlineData("pt", "other")]
    [InlineData("pt-BR", "other")]
    [InlineData("pt-PT", "other")]
    [InlineData("zh", "other")]
    [InlineData("zh-Hans-CN", "other")]
    [InlineData("ja", "other")]
    [InlineData("ko", "other")]
    public void OrdinalCategoriesMatchPinnedCldr(string locale, string expected)
    {
        var expectedList = expected.Split(',');
        Assert.Equal(expectedList, PinnedCategories("ordinal", locale));
        Assert.Equal(expectedList, PluralFormatter.PluralCategories(locale, PluralType.Ordinal));
    }

    /// <summary>A locale without data resolves to the CLDR root rule, which has only other.</summary>
    [Fact]
    public void UnknownLocaleListsOtherOnly()
    {
        Assert.Equal(["other"], PluralFormatter.PluralCategories("xx-YY"));
        Assert.Equal(["other"], PluralFormatter.PluralCategories(string.Empty, PluralType.Ordinal));
    }

    /// <summary>A null locale is rejected.</summary>
    [Fact]
    public void NullLocaleThrows() =>
        Assert.Throws<ArgumentNullException>(() => PluralFormatter.PluralCategories(null!));

    /// <summary>Cardinal selection for representative counts, including the pt versus pt-PT difference.</summary>
    [Theory]
    [InlineData("en", "0", "other")]
    [InlineData("en", "1", "one")]
    [InlineData("en", "1.0", "other")]
    [InlineData("en", "1.5", "other")]
    [InlineData("en", "2", "other")]
    [InlineData("en", "1000000", "other")]
    [InlineData("es", "0", "other")]
    [InlineData("es", "1", "one")]
    [InlineData("es", "1.0", "one")]
    [InlineData("es", "1.5", "other")]
    [InlineData("es", "2", "other")]
    [InlineData("es", "5", "other")]
    [InlineData("es", "1000", "other")]
    [InlineData("es", "1000000", "many")]
    [InlineData("es", "2000000", "many")]
    [InlineData("es", "1000001", "other")]
    [InlineData("es", "1000000.0", "other")]
    [InlineData("es-MX", "1", "one")]
    [InlineData("es-MX", "1000000", "many")]
    [InlineData("pt", "0", "one")]
    [InlineData("pt", "1", "one")]
    [InlineData("pt", "1.5", "one")]
    [InlineData("pt", "2", "other")]
    [InlineData("pt", "1000", "other")]
    [InlineData("pt", "1000000", "many")]
    [InlineData("pt", "2000000", "many")]
    [InlineData("pt-BR", "0", "one")]
    [InlineData("pt-BR", "1", "one")]
    [InlineData("pt-BR", "1.5", "one")]
    [InlineData("pt-BR", "2", "other")]
    [InlineData("pt-BR", "1000000", "many")]
    [InlineData("pt-PT", "0", "other")]
    [InlineData("pt-PT", "1", "one")]
    [InlineData("pt-PT", "1.5", "other")]
    [InlineData("pt-PT", "2", "other")]
    [InlineData("pt-PT", "1000000", "many")]
    [InlineData("zh", "0", "other")]
    [InlineData("zh", "1", "other")]
    [InlineData("zh", "1.5", "other")]
    [InlineData("zh", "100", "other")]
    [InlineData("zh-Hans", "1", "other")]
    [InlineData("zh-Hant", "1", "other")]
    [InlineData("zh-CN", "1", "other")]
    [InlineData("zh-Hans-CN", "1", "other")]
    [InlineData("zh-Hans-CN", "1000000", "other")]
    [InlineData("ja", "0", "other")]
    [InlineData("ja", "1", "other")]
    [InlineData("ja", "1.5", "other")]
    [InlineData("ja", "100", "other")]
    [InlineData("ko", "0", "other")]
    [InlineData("ko", "1", "other")]
    [InlineData("ko", "1.5", "other")]
    [InlineData("ko", "100", "other")]
    public void CardinalSelection(string locale, string number, string expected) =>
        Assert.Equal(expected, Format("plural", locale, number));

    /// <summary>Ordinal selection: English 1st, 2nd, 3rd, 4th, 11th and 21st; the other languages always use other.</summary>
    [Theory]
    [InlineData("en", "1", "one")]
    [InlineData("en", "2", "two")]
    [InlineData("en", "3", "few")]
    [InlineData("en", "4", "other")]
    [InlineData("en", "11", "other")]
    [InlineData("en", "12", "other")]
    [InlineData("en", "13", "other")]
    [InlineData("en", "21", "one")]
    [InlineData("en", "22", "two")]
    [InlineData("en", "23", "few")]
    [InlineData("en", "101", "one")]
    [InlineData("es", "1", "other")]
    [InlineData("es", "2", "other")]
    [InlineData("pt-BR", "1", "other")]
    [InlineData("pt-PT", "1", "other")]
    [InlineData("zh", "1", "other")]
    [InlineData("zh-Hans-CN", "3", "other")]
    [InlineData("ja", "1", "other")]
    [InlineData("ja", "21", "other")]
    [InlineData("ko", "1", "other")]
    public void OrdinalSelection(string locale, string number, string expected) =>
        Assert.Equal(expected, Format("selectordinal", locale, number));

    /// <summary>A branch for a category the language lacks is never chosen and no diagnostic is raised: ja uses other.</summary>
    [Fact]
    public void MissingCategoryBranchIsIgnoredAndOtherIsUsedInJapanese() =>
        Assert.Equal("1 y", Format("{n, plural, one {# x} other {# y}}", "ja", "1"));

    /// <summary>A many branch is ignored in English and other is used, with no diagnostic.</summary>
    [Fact]
    public void ManyBranchIsIgnoredAndOtherIsUsedInEnglish() =>
        Assert.Equal("O", Format("{n, plural, many {M} other {O}}", "en", "1000000"));

    /// <summary>The same many branch is chosen in Spanish, confirming the English result comes from the rule.</summary>
    [Fact]
    public void ManyBranchIsUsedInSpanishForMillions() =>
        Assert.Equal("M", Format("{n, plural, many {M} other {O}}", "es", "1000000"));

    static string Format(string keywordOrPattern, string locale, string number)
    {
        var pattern = keywordOrPattern.Contains(' ')
            ? keywordOrPattern
            : AllCategories.Replace("%KEYWORD%", keywordOrPattern);
        return new MessageFormatter().FormatMessage(pattern,
            new Dictionary<string, object?> { ["n"] = MessageNumber.Parse(number) },
            CultureInfo.GetCultureInfo(locale));
    }

    static string[] PinnedCategories(string type, string locale)
    {
        var file = type == "cardinal" ? "plurals.xml" : "ordinals.xml";
        var document = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "cldr", file));
        var rules = document.Descendants("plurals").First(plurals => plurals.Attribute("type")!.Value == type)
            .Elements("pluralRules").ToList();
        var normalized = locale.Replace('-', '_');
        var language = normalized.Split('_')[0];
        foreach (var candidate in new[] { normalized, language, "root" })
        {
            var group = rules.FirstOrDefault(rule => rule.Attribute("locales")!.Value.Split(' ').Contains(candidate));
            if (group is not null)
            {
                return group.Elements("pluralRule").Select(rule => rule.Attribute("count")!.Value).ToArray();
            }
        }

        throw new InvalidOperationException($"No pinned {type} rule for {locale}");
    }
}
