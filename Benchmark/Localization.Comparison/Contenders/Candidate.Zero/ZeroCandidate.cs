using MASS4.Localization;

namespace MASS4.LocalizationComparison.Candidates;

/// <summary>Candidate zero, the extracted <c>MASS4.Localization</c>, on both axes.</summary>
public sealed class ZeroCandidate : IFormatterCandidate, IPluralCandidate, IBackendCandidate, IBackendFactory
{
    /// <inheritdoc cref="IFormatterCandidate.Name"/>
    public string Name => "candidate-zero";

    /// <inheritdoc/>
    public string Format(string message, string locale, decimal? count, IReadOnlyDictionary<string, object?>? values) =>
        MessageFormatter.Format(message, count, locale, values);

    /// <inheritdoc/>
    public string Category(string locale, decimal number, bool ordinal) =>
        ordinal ? Outcome.Unsupported : PluralRules.GetCategory(locale, number).ToString().ToLowerInvariant();

    /// <inheritdoc/>
    public string Resolve(PipelineCase pipeline)
    {
        var service = new LocaleService(pipeline.DefaultLocale);
        foreach (var (locale, entries) in pipeline.Tables)
        {
            var table = new StringTable(locale);
            foreach (var entry in entries)
            {
                table.Add(new StringTableEntry
                {
                    Key = entry.Key,
                    Source = entry.Source,
                    Translation = entry.Translation,
                    Plurals = entry.Plurals?.ToDictionary(
                        static pair => Enum.Parse<PluralCategory>(pair.Key, ignoreCase: true),
                        static pair => pair.Value) ?? [],
                });
            }

            service.AddTable(table);
        }

        service.SetLocale(pipeline.ActiveLocale);
        var text = service.Translate(pipeline.Key, pipeline.Fallback, CorpusValues.ParseCount(pipeline.Count));
        return pipeline.FormatArgs is null ? text : string.Format(CultureInfo.CurrentCulture, text,
            [.. pipeline.FormatArgs]);
    }

    /// <summary>Creates a service; both presets map onto its single built-in chain, and edges do not exist.</summary>
    /// <param name="setup">The setup.</param>
    /// <returns>The context.</returns>
    public IBackendContext Create(BackendSetup setup)
    {
        if (setup.Edges is not null)
        {
            throw new NotSupportedException("LocaleService has no per-locale fallback edges");
        }

        var service = new LocaleService(setup.DefaultLocale);
        foreach (var (locale, keys) in setup.Tables)
        {
            var table = new StringTable(locale);
            foreach (var (key, text) in keys)
            {
                table.Add(new StringTableEntry { Key = key, Source = key, Translation = text });
            }

            service.AddTable(table);
        }

        return new Context(service);
    }

    sealed class Context(LocaleService service) : IBackendContext
    {
        public void SetLocale(string locale) => service.SetLocale(locale);

        public string Translate(string key) => service.Translate(key, key);
    }
}
