using System.Text.RegularExpressions;

namespace MASS4.LocalizationComparison;

/// <summary>
/// One corpus message written in a candidate's own syntax: a pattern, plus key-suffix variants and the API call for
/// libraries that store variants as separate keys rather than inside one pattern.
/// </summary>
public sealed class NativeEntry
{
    /// <summary>The pattern in the candidate's syntax, or the base text for key-suffix libraries.</summary>
    public string? Pattern { get; set; }

    /// <summary>Key-suffix variants (for example <c>one</c>, <c>other</c>, <c>female</c>) for key-suffix
    /// libraries.</summary>
    public Dictionary<string, string>? Variants { get; set; }

    /// <summary>The API a key-suffix library is called through: <c>get</c>, <c>plural</c> or <c>gender</c>.</summary>
    public string? Call { get; set; }

    /// <summary>The value that drives <see cref="Call"/>: the count or gender argument name.</summary>
    public string? Selector { get; set; }

    /// <summary>Values replacing the corpus values, for syntaxes that need different argument names or types.</summary>
    public Dictionary<string, JsonElement>? Values { get; set; }

    /// <summary>Why the rewrite looks the way it does, or why the case is inexpressible.</summary>
    public string? Note { get; set; }
}

/// <summary>A native-syntax corpus file: one entry per edge case; a <c>null</c> entry means inexpressible.</summary>
public sealed class NativeFile
{
    /// <summary>What the file covers.</summary>
    public string? Description { get; set; }

    /// <summary>Entries keyed by edge-case id; <c>null</c> marks a case the syntax cannot express.</summary>
    public Dictionary<string, NativeEntry?> Cases { get; set; } = [];
}

/// <summary>A formatter whose syntax stores variants as keys, so it needs the whole native entry, not just a
/// pattern.</summary>
public interface INativeFormatterCandidate : IFormatterCandidate
{
    /// <summary>Formats one native entry; the harness sets the thread culture before calling.</summary>
    /// <param name="entry">The native entry.</param>
    /// <param name="locale">The locale whose rules apply.</param>
    /// <param name="count">The plural count, or <c>null</c>.</param>
    /// <param name="values">Named values, or <c>null</c>.</param>
    /// <returns>The formatted text.</returns>
    string Format(NativeEntry entry, string locale, decimal? count, IReadOnlyDictionary<string, object?>? values);
}

/// <summary>Syntax identifiers, native corpus loading, and the automatic rewrite of plain engine messages.</summary>
public static partial class NativeSyntax
{
    /// <summary>ICU MessageFormat 1; corpus messages are used unchanged.</summary>
    public const string Icu = "icu";

    /// <summary>Project Fluent (FTL); the message id is always <c>msg</c>.</summary>
    public const string Fluent = "fluent";

    /// <summary>SmartFormat placeholders and extensions.</summary>
    public const string SmartFormat = "smartformat";

    /// <summary>Prowl.Rosetta <c>{{name}}</c> interpolation with key-suffix variants.</summary>
    public const string Rosetta = "rosetta";

    /// <summary>The declaration every Fluent corpus pattern starts with.</summary>
    public const string FluentPrefix = "msg = ";

    /// <summary>The value an engine call site formats into <c>{0}</c>.</summary>
    public const string FirstArgument = "Main.scene";

    /// <summary>The value an engine call site formats into <c>{1}</c>.</summary>
    public const string SecondArgument = "House";

    /// <summary>Loads the native corpus for a syntax.</summary>
    /// <param name="directory">The corpus directory.</param>
    /// <param name="syntax">The syntax.</param>
    /// <returns>The native file.</returns>
    public static NativeFile Load(string directory, string syntax) =>
        JsonSerializer.Deserialize<NativeFile>(File.ReadAllText(Path.Combine(directory, "native", syntax + ".json")),
            CorpusJson.ReadOptions)
        ?? throw new InvalidDataException($"Native corpus '{syntax}' is empty.");

    /// <summary>
    /// Rewrites a plain engine message (text plus <c>{0}</c>-style placeholders, no plural or select blocks) into a
    /// syntax, with the values the call site would pass.
    /// </summary>
    /// <param name="syntax">The target syntax.</param>
    /// <param name="message">The engine message.</param>
    /// <returns>The native entry and its values.</returns>
    public static (NativeEntry Entry, Dictionary<string, object?> Values) ConvertPlain(string syntax, string message)
    {
        var values = new Dictionary<string, object?>();
        foreach (Match match in Placeholder().Matches(message))
        {
            var index = match.Groups[1].Value;
            values[ArgumentName(syntax, index)] = index == "0" ? FirstArgument : SecondArgument;
        }

        return (new NativeEntry { Pattern = ConvertPattern(syntax, message), Call = syntax == Rosetta ? "get" : null },
            values);
    }

    static string ConvertPattern(string syntax, string message) => syntax switch
    {
        Icu => message,
        Fluent => RewriteFluent(message),
        SmartFormat => RewriteSmartFormat(message),
        Rosetta => Rewrite(message, static name => $"{{{{{name}}}}}", static brace => brace.ToString(), Rosetta),
        _ => throw new ArgumentOutOfRangeException(nameof(syntax), syntax, null),
    };

    static string RewriteFluent(string message) => FluentPrefix + Rewrite(message, static name => $"{{ ${name} }}",
        static brace => $"{{\"{brace}\"}}", Fluent);

    static string RewriteSmartFormat(string message) => Rewrite(message, static name => $"{{{name}}}",
        static brace => "\\" + brace, SmartFormat);

    /// <summary>The text an engine call site intends to display: the message with its positional arguments
    /// applied.</summary>
    /// <param name="message">The engine message.</param>
    /// <returns>The intended text.</returns>
    public static string Intent(string message) =>
        Placeholder().Replace(message, static match => match.Groups[1].Value == "0" ? FirstArgument : SecondArgument);

    /// <summary>The message text of a native pattern, without the syntax's message declaration.</summary>
    /// <param name="syntax">The syntax.</param>
    /// <param name="pattern">The native pattern.</param>
    /// <returns>The text a translator edits.</returns>
    public static string Body(string syntax, string pattern) =>
        syntax == Fluent && pattern.StartsWith(FluentPrefix,
            StringComparison.Ordinal) ? pattern[FluentPrefix.Length..] : pattern;

    /// <summary>Removes Unicode bidi isolation marks, so isolating and non-isolating outputs compare on their
    /// text.</summary>
    /// <param name="text">The output.</param>
    /// <returns>The text without FSI/PDI.</returns>
    public static string StripIsolation(string text) => text.Replace("⁨", string.Empty).Replace("⁩", string.Empty);

    static string ArgumentName(string syntax, string index) => syntax == Icu ? index : "p" + index;

    static string Rewrite(string message, Func<string, string> placeholder, Func<char, string> brace, string syntax)
    {
        var text = new StringBuilder(message.Length + 8);
        var last = 0;
        foreach (Match match in Placeholder().Matches(message))
        {
            AppendLiteral(text, message.AsSpan(last, match.Index - last), brace);
            text.Append(placeholder(ArgumentName(syntax, match.Groups[1].Value)));
            last = match.Index + match.Length;
        }

        AppendLiteral(text, message.AsSpan(last), brace);
        return text.ToString();
    }

    static void AppendLiteral(StringBuilder text, ReadOnlySpan<char> literal, Func<char, string> brace)
    {
        foreach (var c in literal)
        {
            if (c is '{' or '}')
            {
                text.Append(brace(c));
            }
            else
            {
                text.Append(c);
            }
        }
    }

    [GeneratedRegex(@"\{(\d+)\}")]
    private static partial Regex Placeholder();
}
