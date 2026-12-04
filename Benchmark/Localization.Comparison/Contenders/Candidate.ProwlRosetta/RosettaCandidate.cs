using Prowl.Rosetta;

namespace MASS4.LocalizationComparison.Candidates;

/// <summary>Prowl.Rosetta: the static <see cref="Loc"/> over in-memory providers, on both axes.</summary>
public sealed class RosettaCandidate : INativeFormatterCandidate, IPluralCandidate, IBackendFactory
{
    const string Key = "msg";

    const string TextKey = "text";

    static readonly string[] Categories = ["zero", "one", "two", "few", "many", "other"];

    /// <inheritdoc cref="IFormatterCandidate.Name"/>
    public string Name => "prowl-rosetta";

    /// <inheritdoc/>
    public string Syntax => NativeSyntax.Rosetta;

    /// <inheritdoc/>
    public string Format(string message, string locale, decimal? count, IReadOnlyDictionary<string, object?>? values) =>
        Format(new NativeEntry { Pattern = message, Call = "get" }, locale, count, values);

    /// <inheritdoc/>
    public string Format(NativeEntry entry, string locale, decimal? count, IReadOnlyDictionary<string, object?>? values)
    {
        var translations = entry.Call switch
        {
            "get" => new Dictionary<string, string> { [Key] = entry.Pattern! },
            "plural" => entry.Variants!.ToDictionary(static pair => $"{Key}.{pair.Key}", static pair => pair.Key)
                .Concat(entry.Variants!.ToDictionary(static pair => $"{TextKey}.{pair.Key}", static pair => pair.Value))
                .ToDictionary(),
            _ => entry.Variants!.ToDictionary(static pair => $"{Key}.{pair.Key}", static pair => pair.Value),
        };
        Loc.Configure(config => config.AddProvider(new InMemoryProvider(locale,
            translations)).SetFallbackLocale(locale).SetLocale(locale));

        // Loc renders argument objects with ToString(), which follows the thread culture.
        var arguments = (values ?? new Dictionary<string, object?>())
            .Where(static pair => pair.Value is not null)
            .ToDictionary(static pair => pair.Key, static pair => pair.Value!.ToString()!);
        var selected = entry.Selector is null ? null : values?.GetValueOrDefault(entry.Selector);
        return entry.Call switch
        {
            "get" => Loc.Get(Key, arguments),
            "plural" => Plural((int)Convert.ToDecimal(selected, CultureInfo.InvariantCulture), arguments),
            "gender" => Loc.GetGender(Key, (selected as string) switch
            {
                "female" => Gender.Female,
                "male" => Gender.Male,
                _ => Gender.Other
            }, arguments),
            _ => throw new InvalidDataException($"Unknown Rosetta call '{entry.Call}'."),
        };
    }

    // GetPlural(key, count, args) reflects over the args object's properties, so a dictionary throws
    // TargetParameterCountException. This keeps its semantics: the category GetPlural picks (msg.<category> holds the
    // category name), then the variant text interpolated with {{count}} overwritten by the int count.
    static string Plural(int count, Dictionary<string, string> arguments)
    {
        var category = Loc.GetPlural(Key, count);
        arguments["count"] = count.ToString(CultureInfo.CurrentCulture);
        return category.StartsWith(Key + ".", StringComparison.Ordinal) ? category : Loc.Get($"{TextKey}.{category}",
            arguments);
    }

    /// <inheritdoc/>
    public string Category(string locale, decimal number, bool ordinal) =>
        ordinal
            ? Outcome.Unsupported
            : Format(new NativeEntry
            {
                Call = "plural",
                Selector = "n",
                Variants = Categories.ToDictionary(static c => c, static c => c)
            },
                locale, null, new Dictionary<string, object?> { ["n"] = number });

    /// <summary>Reconfigures the global <see cref="Loc"/>; a preset maps onto its one chain (current →
    /// fallback).</summary>
    /// <param name="setup">The setup.</param>
    /// <returns>The context.</returns>
    public IBackendContext Create(BackendSetup setup)
    {
        if (setup.Edges is not null)
        {
            throw new NotSupportedException("Loc has one fallback locale and no per-locale edges");
        }

        Loc.Configure(config =>
        {
            foreach (var (locale, keys) in setup.Tables)
            {
                config.AddProvider(new InMemoryProvider(locale, keys.ToDictionary()));
            }

            config.SetFallbackLocale(setup.DefaultLocale).SetLocale(setup.DefaultLocale);
        });
        return new Context();
    }

    sealed class Context : IBackendContext
    {
        public void SetLocale(string locale) => Loc.SetLocale(locale);

        public string Translate(string key) => Loc.Get(key);

        public IDisposable? BeginScope(string locale) => Loc.BeginScope(locale);
    }
}
