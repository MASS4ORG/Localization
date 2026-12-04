using I18Next.Net;
using I18Next.Net.Backends;
using I18Next.Net.ICU;
using I18Next.Net.Plugins;

namespace MASS4.LocalizationComparison.Candidates;

/// <summary>I18Next.Net with its ICU interpolator: every message goes through the full translate stack.</summary>
/// <param name="name">The report name.</param>
public sealed class I18NextIcuFormatter(string name) : IFormatterCandidate
{
    const string MessageKey = "msg";

    /// <inheritdoc/>
    public string Name => name;

    /// <inheritdoc/>
    public string Format(string message, string locale, decimal? count, IReadOnlyDictionary<string, object?>? values)
    {
        var backend = new InMemoryBackend();
        backend.AddTranslation(locale, "translation", MessageKey, message);
        var i18n = new I18NextNet(backend, new DefaultTranslator(backend, new MessageFormatInterpolator()));
        var arguments = values?.ToDictionary(static pair => pair.Key, static pair => pair.Value) ?? [];
        return i18n.T(locale, MessageKey, arguments);
    }
}

/// <summary>The plural readings I18Next.Net offers outside ICU messages.</summary>
public enum I18NextPluralReading
{
    /// <summary>The translator's default JSON v3 suffixes, from a count converted to <c>int</c>.</summary>
    TranslatorV3,

    /// <summary>The translator's JSON v4 category suffixes, from a count converted to <c>int</c>.</summary>
    TranslatorV4,

    /// <summary>The static <c>GetPluralCategory(string, decimal)</c>, which the translator never calls.</summary>
    StaticDecimal,
}

/// <summary>I18Next.Net plural lookup in one of its readings.</summary>
/// <param name="name">The report name.</param>
/// <param name="reading">The reading.</param>
public sealed class I18NextPlurals(string name, I18NextPluralReading reading) : IPluralCandidate
{
    readonly DefaultPluralResolver resolver = new()
    {
        JsonFormatVersion = reading == I18NextPluralReading.TranslatorV4 ? JsonFormat.Version4 : JsonFormat.Version3,
    };

    /// <inheritdoc/>
    public string Name => name;

    /// <inheritdoc/>
    public string Category(string locale, decimal number, bool ordinal)
    {
        if (reading == I18NextPluralReading.StaticDecimal)
        {
            return ordinal ? Outcome.Unsupported : DefaultPluralResolver.GetPluralCategory(locale, number);
        }

        // The conversion DefaultTranslator applies to the count argument before choosing a suffix.
        var count = (int)Convert.ChangeType(number, typeof(int), CultureInfo.InvariantCulture);
        return ordinal
            ? resolver.GetOrdinalPluralSuffix(locale, count).Replace("_ordinal_", string.Empty,
                StringComparison.Ordinal)
            : resolver.GetPluralSuffix(locale, count).TrimStart('_') is { Length: > 0 } suffix ? suffix : "(none)";
    }
}

/// <summary>I18Next.Net as an axis B backend: in-memory tables, per-language fallback maps and fallback
/// languages.</summary>
public sealed class I18NextBackend : IBackendFactory
{
    /// <inheritdoc/>
    public string Name => "i18next-net";

    /// <summary>Creates an instance; a requested preset maps onto its one built-in chain.</summary>
    /// <param name="setup">The setup.</param>
    /// <returns>The context.</returns>
    public IBackendContext Create(BackendSetup setup)
    {
        var backend = new InMemoryBackend();
        foreach (var (locale, keys) in setup.Tables)
        {
            foreach (var (key, text) in keys)
            {
                backend.AddTranslation(locale, "translation", key, text);
            }
        }

        var i18n = new I18NextNet(backend, new DefaultTranslator(backend));
        i18n.SetFallbackLanguages(setup.DefaultLocale);
        foreach (var (locale, fallbacks) in setup.Edges ?? new Dictionary<string, string[]>())
        {
            i18n.SetLanguageFallbacks(locale, fallbacks);
        }

        return new Context(i18n);
    }

    sealed class Context(I18NextNet i18n) : IBackendContext
    {
        public void SetLocale(string locale) => i18n.Language = locale;

        public string Translate(string key) => i18n.T(key);
    }
}
