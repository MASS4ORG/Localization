using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using ICU4N.Globalization;
using ICU4N.Text;

namespace MASS4.LocalizationComparison.Candidates;

/// <summary>
/// ICU4N, the ICU4J port with ICU 60 data. Plurals use the public <c>PluralRules.Select(double)</c>; the package keeps
/// <c>MessageFormat</c> internal, so the formatter is reached through reflection and serves only as an ICU-semantics
/// reference.
/// </summary>
public sealed class Icu4nCandidate : IFormatterCandidate, IPluralCandidate
{
    const string MessageFormatType = "ICU4N.Text.MessageFormat";

    static readonly Type MessageFormat = typeof(PluralRules).Assembly.GetType(MessageFormatType, throwOnError: true)!;

    static readonly ConstructorInfo Constructor = MessageFormat.GetConstructor(
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, [typeof(string), typeof(UCultureInfo)])
        ?? throw new MissingMethodException(MessageFormatType, ".ctor(string, UCultureInfo)");

    static readonly MethodInfo FormatObject = MessageFormat.GetMethod("Format",
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, [typeof(object)])
        ?? throw new MissingMethodException(MessageFormatType, "Format(object)");

    /// <inheritdoc cref="IFormatterCandidate.Name"/>
    public string Name => "icu4n";

    /// <inheritdoc/>
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Evaluation runner; never trimmed.")]
    public string Format(string message, string locale, decimal? count, IReadOnlyDictionary<string, object?>? values)
    {
        var format = Constructor.Invoke([message, new UCultureInfo(locale)]);
        IDictionary<string, object> arguments = values?.ToDictionary(static pair => pair.Key,
            static pair => pair.Value!) ?? [];
        try
        {
            return (string)FormatObject.Invoke(format, [arguments])!;
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            throw exception.InnerException;
        }
    }

    /// <inheritdoc/>
    public string Category(string locale, decimal number, bool ordinal) =>
        PluralRules.GetInstance(new UCultureInfo(locale), ordinal ? PluralType.Ordinal : PluralType.Cardinal)
            .Select((double)number);
}
