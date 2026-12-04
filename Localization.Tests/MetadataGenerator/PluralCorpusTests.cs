using System.Globalization;
using System.Text.Json;

namespace MASS4.Localization.Tests.MetadataGenerator;

/// <summary>The fork selects every pinned cardinal and ordinal reference through its public message API.</summary>
public class PluralCorpusTests
{
    /// <summary>All independently regenerated CLDR 48.1 cases retain their diagnostic identifiers.</summary>
    public static TheoryData<string, string, string, string, string> Cases
    {
        get
        {
            using var document = JsonDocument.Parse(File.ReadAllText(
                Path.Combine(AppContext.BaseDirectory, "corpus", "plurals.json")));
            var data = new TheoryData<string, string, string, string, string>();
            foreach (var item in document.RootElement.GetProperty("cases").EnumerateArray())
            {
                data.Add(item.GetProperty("id").GetString()!, item.GetProperty("locale").GetString()!,
                    item.GetProperty("number").GetString()!, item.GetProperty("kind").GetString()!,
                    item.GetProperty("reference").GetString()!);
            }

            return data;
        }
    }

    /// <summary>Selection agrees with the independent same-release reference, including fractions and negatives.</summary>
    [Theory]
    [MemberData(nameof(Cases))]
    public void SelectsReference(string id, string locale, string number, string kind, string reference)
    {
        var formatter = new MessageFormatter();
        var keyword = kind == "ordinal" ? "selectordinal" : "plural";
        var pattern = "{n, " + keyword + ", zero {zero} one {one} two {two} few {few} many {many} other {other}}";
        var actual = formatter.FormatMessage(pattern,
            new Dictionary<string, object?> { ["n"] = MessageNumber.Parse(number) },
            CultureInfo.GetCultureInfo(locale));
        Assert.True(actual == reference, $"{id}: {actual} != {reference}");
    }
}
