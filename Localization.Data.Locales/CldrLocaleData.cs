using System.Collections.Frozen;

namespace MASS4.Localization;

/// <summary>CLDR 48.1 locale-only data, selected independently of numeric/date formatting data.</summary>
public sealed class CldrLocaleData : ILocaleFallbackData
{
    static readonly Lazy<Maps> Data = new(Load);

    /// <inheritdoc/>
    public string Version => "48.1";

    /// <inheritdoc/>
    public string? GetParent(string locale) => Data.Value.Parents.GetValueOrDefault(locale.Replace('_', '-'));

    /// <inheritdoc/>
    public string? GetLikelyLocale(string locale) => Data.Value.Likely.GetValueOrDefault(locale.Replace('_', '-'));

    static Maps Load()
    {
        using var stream = typeof(CldrLocaleData).Assembly.GetManifestResourceStream(
            "MASS4.Localization.Data.Locales.locale-data.bin")
            ?? throw new InvalidOperationException("The pinned CLDR locale resource is missing.");
        using var reader = new BinaryReader(stream);
        if (reader.ReadString() != "48.1")
        {
            throw new InvalidDataException("The CLDR locale resource version differs from the provider.");
        }

        return new Maps(Read(reader), Read(reader));
    }

    static FrozenDictionary<string, string> Read(BinaryReader reader)
    {
        var count = reader.ReadInt32();
        var values = new Dictionary<string, string>(count, StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < count; index++)
        {
            values.Add(reader.ReadString(), reader.ReadString());
        }

        return values.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }

    sealed record Maps(FrozenDictionary<string, string> Parents, FrozenDictionary<string, string> Likely);
}
