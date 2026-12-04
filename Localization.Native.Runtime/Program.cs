using MASS4.Localization;
using MASS4.Localization.Native;

var probe = new LocalizationSmoke();
var result = HardgateHost.Run(probe, args);
if (args is ["smoke"])
{
    probe.CheckLoading();
    probe.CheckLocalePolicy();
}

return result;

/// <summary>Localization through its dictionary API with a cached formatter and culture per call.</summary>
sealed class LocalizationSmoke : ISmokeFormatter
{
    readonly MessageFormatter formatter = new();
    readonly Dictionary<string, PreparedMessage> patterns = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public string Format(string pattern, string locale, IReadOnlyDictionary<string, object?> values)
    {
        if (!patterns.TryGetValue(pattern, out var prepared))
        {
            prepared = formatter.Prepare(pattern);
            patterns[pattern] = prepared;
        }

        return prepared.Format(values, CultureInfo.GetCultureInfo(locale));
    }

    /// <summary>Exercises validation and missing-argument diagnostics in the trimmed executable.</summary>
    public void CheckLoading()
    {
        var diagnostics = 0;
        formatter.Diagnostic += _ => diagnostics++;
        var missing = formatter.FormatMessage("{missing}", new Dictionary<string, object?>(),
            CultureInfo.InvariantCulture);
        var invalid = formatter.Validate("{unclosed").Count;
        if (missing != "{missing}" || diagnostics != 1 || invalid != 1)
        {
            throw new InvalidOperationException("Trimmed load/diagnostic behavior differs.");
        }

        Console.WriteLine($"missing\t{missing}");
        Console.WriteLine($"diagnostics\t{diagnostics}");
        Console.WriteLine($"invalid-pattern\t{invalid}");
    }

    /// <summary>Exercises context resolution and source-generated table loading in the trimmed executable.</summary>
    public void CheckLocalePolicy()
    {
        var options = new LocaleFallbackOptions("zh")
        {
            InitialLocale = "pt-PT",
            Edges = new Dictionary<string, IReadOnlyList<string>> { ["pt-PT"] = ["pt-BR"] },
#if LOCALE_DATA
            Preset = LocaleFallbackPreset.Cldr,
#endif
        };
#if LOCALE_DATA
        var data = new CldrLocaleData();
        var context = new LocaleService(options, data);
        if (data.Version != "48.1" || data.GetParent("es-AR") != "es-419")
        {
            throw new InvalidOperationException("Trimmed CLDR locale data differs.");
        }
#else
        var context = new LocaleService(options);
#endif
        context.AddTable(StringTableJson.Load("""
            {"locale":"pt-BR","entries":[{"key":"files","source":"files",
            "translation":"{count, plural, one {# arquivo} other {# arquivos}}"}]}
            """));
        var text = context.Translate("files", count: 2);
        if (text != "2 arquivos" || context.Translate("missing") != "missing")
        {
            throw new InvalidOperationException("Trimmed locale policy differs.");
        }

        Console.WriteLine($"locale-policy\t{text}");
    }
}
