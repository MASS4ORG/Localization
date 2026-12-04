using System.Globalization;
using System.Text.Json;

namespace MASS4.Localization.Tests;

/// <summary>Reference messages exercise ICU constructs and plain interpolation through the dictionary API.</summary>
public class FormatterCorpusTests
{
    /// <summary>Every unambiguous reference is checked independently of the current thread culture.</summary>
    [Theory]
    [InlineData("format-edge.json")]
    [InlineData("format-messages.json")]
    public void FormatsReferenceMessages(string file)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "corpus", file)));
        var formatter = new MessageFormatter();
        var checkedCases = 0;
        foreach (var item in document.RootElement.GetProperty("cases").EnumerateArray())
        {
            if (!item.TryGetProperty("reference", out var reference))
            {
                continue;
            }

            var values = new Dictionary<string, object?>();
            if (item.TryGetProperty("values", out var encoded))
            {
                foreach (var value in encoded.EnumerateObject())
                {
                    values[value.Name] = Decode(value.Value);
                }
            }

            if (item.TryGetProperty("count", out var count))
            {
                values.TryAdd("count", decimal.Parse(count.GetString()!, CultureInfo.InvariantCulture));
            }

            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = item.TryGetProperty("culture", out var culture)
                    ? CultureInfo.GetCultureInfo(culture.GetString()!) : CultureInfo.InvariantCulture;
                var actual = formatter.FormatMessage(item.GetProperty("message").GetString()!, values,
                    CultureInfo.GetCultureInfo(item.GetProperty("locale").GetString()!));
                Assert.True(reference.GetString() == actual, $"{item.GetProperty("id")}: {actual} != {reference}");
                checkedCases++;
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        Assert.Equal(file == "format-messages.json" ? 228 : 65, checkedCases);
    }

    static object? Decode(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => value.GetString(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Null => null,
        JsonValueKind.Number => DecodeNumber(value),
        JsonValueKind.Object => DecodeTyped(value),
        _ => throw new InvalidDataException("Unsupported reference value."),
    };

    static object DecodeNumber(JsonElement value)
    {
        if (value.GetRawText().AsSpan().IndexOfAny('.', 'e', 'E') >= 0)
        {
            return value.GetDecimal();
        }

        return value.GetInt64();
    }

    static object DecodeTyped(JsonElement value)
    {
        var text = value.GetProperty("value").ToString();
        return value.GetProperty("type").GetString() switch
        {
            "int" => int.Parse(text, CultureInfo.InvariantCulture),
            "double" => double.Parse(text, CultureInfo.InvariantCulture),
            "decimal" => decimal.Parse(text, CultureInfo.InvariantCulture),
            "date" => DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
            "dateTimeOffset" => DateTimeOffset.Parse(text, CultureInfo.InvariantCulture),
            _ => throw new InvalidDataException("Unsupported reference type."),
        };
    }
}
