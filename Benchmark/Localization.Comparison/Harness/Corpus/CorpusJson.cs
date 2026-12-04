namespace MASS4.LocalizationComparison;

/// <summary>Reads and writes corpus files with a stable, diff-friendly JSON shape.</summary>
public static class CorpusJson
{
    static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        NewLine = "\n",
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <summary>The serializer options every corpus and results file uses.</summary>
    public static JsonSerializerOptions ReadOptions => Options;

    /// <summary>The directory holding the corpus files next to the running assembly.</summary>
    public static string DefaultDirectory => Path.Combine(AppContext.BaseDirectory, "corpus");

    /// <summary>Loads a corpus file.</summary>
    /// <typeparam name="TCase">The case shape.</typeparam>
    /// <param name="path">The file path.</param>
    /// <returns>The parsed file.</returns>
    public static CorpusFile<TCase> Load<TCase>(string path) =>
        JsonSerializer.Deserialize<CorpusFile<TCase>>(File.ReadAllText(path), Options)
        ?? throw new InvalidDataException($"Corpus file '{path}' is empty.");

    /// <summary>Writes a corpus file, ending it with a newline.</summary>
    /// <typeparam name="TCase">The case shape.</typeparam>
    /// <param name="path">The file path.</param>
    /// <param name="file">The file content.</param>
    public static void Save<TCase>(string path, CorpusFile<TCase> file) =>
        File.WriteAllText(path, JsonSerializer.Serialize(file, Options) + "\n");
}

/// <summary>
/// Decodes corpus values: JSON strings, booleans and null map directly; integers become <see cref="long"/> and
/// fractional numbers <see cref="decimal"/>; <c>{"type": …, "value": …}</c> objects select <c>int</c>, <c>double</c>,
/// <c>decimal</c>, <c>date</c> (<see cref="DateTime"/>) or <c>dateTimeOffset</c> explicitly.
/// </summary>
public static class CorpusValues
{
    /// <summary>Decodes every value of a case.</summary>
    /// <param name="values">The encoded values, or <c>null</c>.</param>
    /// <returns>The decoded values, or <c>null</c> when none were given.</returns>
    public static Dictionary<string, object?>? Decode(Dictionary<string, JsonElement>? values) =>
        values?.ToDictionary(static pair => pair.Key, static pair => Decode(pair.Value));

    /// <summary>Decodes one value.</summary>
    /// <param name="element">The encoded value.</param>
    /// <returns>The CLR value a call site would pass.</returns>
    public static object? Decode(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => element.GetString(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Null => null,
        JsonValueKind.Number => DecodeNumber(element.GetRawText()),
        JsonValueKind.Object => DecodeTyped(element),
        _ => throw new InvalidDataException($"Unsupported corpus value: {element.GetRawText()}"),
    };

    /// <summary>Parses decimal text exactly, keeping trailing zeros.</summary>
    /// <param name="text">Invariant decimal text, or <c>null</c>.</param>
    /// <returns>The value, or <c>null</c>.</returns>
    public static decimal? ParseCount(string? text) =>
        text is null ? null : decimal.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);

    // Statements rather than a conditional expression, which would widen the long branch to decimal.
    static object DecodeNumber(string raw)
    {
        if (raw.AsSpan().IndexOfAny('.', 'e', 'E') >= 0)
        {
            return decimal.Parse(raw, NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        return long.Parse(raw, CultureInfo.InvariantCulture);
    }

    static object DecodeTyped(JsonElement element)
    {
        var type = element.GetProperty("type").GetString();
        var value = element.GetProperty("value");
        var text = value.ValueKind == JsonValueKind.String ? value.GetString()! : value.GetRawText();
        return type switch
        {
            "int" => int.Parse(text, CultureInfo.InvariantCulture),
            "double" => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture),
            "decimal" => decimal.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture),
            "date" => DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
            "dateTimeOffset" => DateTimeOffset.Parse(text, CultureInfo.InvariantCulture),
            _ => throw new InvalidDataException($"Unknown corpus value type '{type}'."),
        };
    }
}
