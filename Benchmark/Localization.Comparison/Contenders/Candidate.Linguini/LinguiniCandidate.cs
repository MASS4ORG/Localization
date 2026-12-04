using Linguini.Bundle;
using Linguini.Bundle.Builder;
using Linguini.Bundle.Function;
using Linguini.Shared.Types.Bundle;

namespace MASS4.LocalizationComparison.Candidates;

/// <summary>Linguini: Project Fluent, one bundle per message with the default options and NUMBER registered.</summary>
public sealed class LinguiniCandidate : INativeFormatterCandidate, IPluralCandidate
{
    const string Probe =
        "zero] zero\n    [one] one\n    [two] two\n    [few] few\n    [many] many\n   *[other] other\n}";

    /// <inheritdoc cref="IFormatterCandidate.Name"/>
    public string Name => "linguini";

    /// <inheritdoc/>
    public string Syntax => NativeSyntax.Fluent;

    /// <inheritdoc/>
    public string Format(string message, string locale, decimal? count, IReadOnlyDictionary<string, object?>? values) =>
        Format(new NativeEntry { Pattern = message }, locale, count, values);

    /// <inheritdoc/>
    public string Format(NativeEntry entry, string locale, decimal? count, IReadOnlyDictionary<string, object?>? values)
    {
        var bundle = LinguiniBuilder.Builder()
            .CultureInfo(CultureInfo.GetCultureInfo(locale))
            .AddResource(entry.Pattern ?? throw new InvalidDataException("A Fluent entry needs a pattern."))
            .AddFunction("NUMBER", LinguiniFluentFunctions.Number)
            .UncheckedBuild();
        var arguments = new Dictionary<string, IFluentType>();
        foreach (var (name, value) in values ?? new Dictionary<string, object?>())
        {
            if (Convert(value) is { } converted)
            {
                arguments[name] = converted;
            }
        }

        return bundle.TryGetAttrMessage("msg", arguments, out var errors, out var message) || message is not null
            ? message
            : $"<error:fluent:{errors?.FirstOrDefault()}>";
    }

    /// <inheritdoc/>
    public string Category(string locale, decimal number, bool ordinal)
    {
        var selector = ordinal ? "NUMBER($n, type: \"ordinal\")" : "$n";
        return Format(new NativeEntry { Pattern = $"msg = {{ {selector} ->\n    [" + Probe }, locale, null,
            new Dictionary<string, object?> { ["n"] = number });
    }

    static IFluentType? Convert(object? value) => value switch
    {
        null => null,
        string text => (FluentString)text,
        DateTime date => (FluentString)date.ToString("O", CultureInfo.InvariantCulture),
        bool flag => (FluentString)flag.ToString(),
        IConvertible number => FluentNumber.FromString(number.ToString(CultureInfo.InvariantCulture)),
        _ => (FluentString)value.ToString()!,
    };
}
