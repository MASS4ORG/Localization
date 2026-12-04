using MASS4.Localization;

namespace MASS4.LocalizationComparison.Candidates;

/// <summary>Permanent adapter for the fork locale policy and pinned CLDR profile.</summary>
public sealed class LocalizationBackend : IBackendFactory
{
    /// <inheritdoc/>
    public string Name => "localization";
    /// <inheritdoc/>
    public IBackendContext Create(BackendSetup setup)
    {
        var preset = (LocaleFallbackPreset)(int)setup.Preset;
        var options = new LocaleFallbackOptions(setup.DefaultLocale)
        {
            Preset = preset,
            Edges = setup.Edges?.ToDictionary(pair => pair.Key,
                pair => (IReadOnlyList<string>)pair.Value) ?? [],
        };
        var service = new LocaleService(options, preset == LocaleFallbackPreset.Cldr ? new CldrLocaleData() : null);
        foreach (var (locale, entries) in setup.Tables)
        {
            var table = new StringTable(locale);
            foreach (var (key, text) in entries)
            {
                table.Add(new StringTableEntry { Key = key, Source = text, Translation = text });
            }

            service.AddTable(table);
        }

        return new PolicyContext(service);
    }
}

sealed class PolicyContext(LocaleService service) : IBackendContext
{
    /// <inheritdoc/>
    public void SetLocale(string locale) => service.SetLocale(locale);
    /// <inheritdoc/>
    public string Translate(string key) => service.Translate(key);
}
