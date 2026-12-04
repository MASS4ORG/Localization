namespace MASS4.LocalizationComparison;

/// <summary>Output markers the harness compares like any other output.</summary>
public static class Outcome
{
    /// <summary>The candidate does not implement the requested feature.</summary>
    public const string Unsupported = "<unsupported>";

    /// <summary>The candidate's syntax has no way to express the case; the native corpus records it as
    /// <c>null</c>.</summary>
    public const string Inexpressible = "<inexpressible>";

    /// <summary>The marker recorded when a candidate throws.</summary>
    /// <param name="exception">The thrown exception.</param>
    /// <returns><c>&lt;error:TypeName&gt;</c>.</returns>
    public static string Error(Exception exception) => $"<error:{exception.GetType().Name}>";
}

/// <summary>Axis A: a message formatter under comparison.</summary>
public interface IFormatterCandidate
{
    /// <summary>A short report name.</summary>
    string Name { get; }

    /// <summary>The pattern syntax the candidate reads; non-ICU syntaxes receive patterns from
    /// <c>corpus/native/</c>.</summary>
    string Syntax => NativeSyntax.Icu;

    /// <summary>Formats a message; the harness sets the thread culture before calling.</summary>
    /// <param name="message">The raw pattern, already in <see cref="Syntax"/>.</param>
    /// <param name="locale">The locale whose rules apply.</param>
    /// <param name="count">The plural count, or <c>null</c>.</param>
    /// <param name="values">Named values, or <c>null</c>.</param>
    /// <returns>The formatted text, or <see cref="Outcome.Unsupported"/>.</returns>
    string Format(string message, string locale, decimal? count, IReadOnlyDictionary<string, object?>? values);
}

/// <summary>Plural-category lookup a candidate exposes, cardinal and optionally ordinal.</summary>
public interface IPluralCandidate
{
    /// <summary>A short report name.</summary>
    string Name { get; }

    /// <summary>The lower-case CLDR category for a number.</summary>
    /// <param name="locale">The BCP-47 locale.</param>
    /// <param name="number">The number, with its visible fraction digits.</param>
    /// <param name="ordinal">Whether ordinal rather than cardinal rules apply.</param>
    /// <returns>The category, or <see cref="Outcome.Unsupported"/>.</returns>
    string Category(string locale, decimal number, bool ordinal);
}

/// <summary>Axis B: a localization backend resolving keys through tables, fallback and formatting.</summary>
public interface IBackendCandidate
{
    /// <summary>A short report name.</summary>
    string Name { get; }

    /// <summary>Resolves a pipeline case end to end, including any call-site <c>string.Format</c>.</summary>
    /// <param name="pipeline">The case.</param>
    /// <returns>The text the call site would display.</returns>
    string Resolve(PipelineCase pipeline);
}
