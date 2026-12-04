namespace MASS4.LocalizationComparison;

/// <summary>A case tagged with the corpus file it came from.</summary>
/// <typeparam name="TCase">The case shape.</typeparam>
/// <param name="File">The corpus file name.</param>
/// <param name="Case">The case.</param>
public readonly record struct Sourced<TCase>(string File, TCase Case);

/// <summary>
/// The whole corpus: <c>format-*.json</c> message cases, <c>plurals.json</c> category cases and <c>pipeline.json</c>
/// end-to-end cases, grouped by their source file.
/// </summary>
public sealed class Corpus
{
    /// <summary>The prefix shared by message-format corpus files.</summary>
    public const string FormatPrefix = "format-";

    /// <summary>The plural-category corpus file.</summary>
    public const string PluralsFile = "plurals.json";

    /// <summary>The end-to-end corpus file.</summary>
    public const string PipelineFile = "pipeline.json";

    /// <summary>Message-format files by name.</summary>
    public required IReadOnlyDictionary<string, CorpusFile<FormatCase>> FormatFiles { get; init; }

    /// <summary>The plural-category file.</summary>
    public required CorpusFile<PluralCase> PluralFile { get; init; }

    /// <summary>The end-to-end file.</summary>
    public required CorpusFile<PipelineCase> PipelineFileContent { get; init; }

    /// <summary>Every message-format case, file by file in name order.</summary>
    public IEnumerable<Sourced<FormatCase>> Formats =>
        FormatFiles.OrderBy(static pair => pair.Key, StringComparer.Ordinal)
            .SelectMany(static pair => pair.Value.Cases.Select(item => new Sourced<FormatCase>(pair.Key, item)));

    /// <summary>Every plural-category case.</summary>
    public IEnumerable<Sourced<PluralCase>> Plurals =>
        PluralFile.Cases.Select(static item => new Sourced<PluralCase>(PluralsFile, item));

    /// <summary>Every end-to-end case.</summary>
    public IEnumerable<Sourced<PipelineCase>> Pipelines =>
        PipelineFileContent.Cases.Select(static item => new Sourced<PipelineCase>(PipelineFile, item));

    /// <summary>Loads every corpus file in a directory.</summary>
    /// <param name="directory">The corpus directory.</param>
    /// <returns>The corpus.</returns>
    public static Corpus Load(string directory)
    {
        var result = new Corpus
        {
            FormatFiles = Directory.EnumerateFiles(directory, FormatPrefix + "*.json")
            .ToDictionary(static path => Path.GetFileName(path), static path => CorpusJson.Load<FormatCase>(path)),
            PluralFile = CorpusJson.Load<PluralCase>(Path.Combine(directory, PluralsFile)),
            PipelineFileContent = CorpusJson.Load<PipelineCase>(Path.Combine(directory, PipelineFile)),
        };
        var classification = JsonSerializer.Deserialize<Dictionary<string, List<string>>>(
            File.ReadAllText(Path.Combine(directory, "classification.json")), CorpusJson.ReadOptions)
            ?? throw new InvalidDataException("Missing comparison classifications.");
        foreach (var item in result.FormatFiles[GateRunner.EdgeFile].Cases)
        {
            item.Tags = classification.TryGetValue(item.Id, out var tags)
                ? tags : throw new InvalidDataException($"Unclassified formatting case: {item.Id}");
        }

        if (result.DuplicateIds().Any())
        {
            throw new InvalidDataException("Comparison case identifiers must be unique.");
        }

        return result;
    }

    /// <summary>Case identifiers that occur more than once within one file.</summary>
    /// <returns>The duplicates as <c>file#id</c>.</returns>
    public IEnumerable<string> DuplicateIds() =>
        Formats.Select(static item => (item.File, item.Case.Id))
            .Concat(Plurals.Select(static item => (item.File, item.Case.Id)))
            .Concat(Pipelines.Select(static item => (item.File, item.Case.Id)))
            .GroupBy(static key => key)
            .Where(static group => group.Count() > 1)
            .Select(static group => $"{group.Key.File}#{group.Key.Id}");
}
