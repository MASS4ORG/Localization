using System.Globalization;
using MASS4.Localization.Formatting;

namespace MASS4.Localization.Tests;

/// <summary>Unresolved values stay visible and are reported instead of erasing authored text.</summary>
public class MessageDiagnosticTests
{
    /// <summary>Missing named and positional arguments retain their literal placeholders.</summary>
    [Theory]
    [InlineData("{name} joined")]
    [InlineData("{0} joined")]
    public void MissingArgumentsRemainVisible(string pattern)
    {
        var formatter = new MessageFormatter();
        Assert.Equal(pattern, formatter.FormatMessage(pattern, new Dictionary<string, object?>(),
            CultureInfo.InvariantCulture));
    }

    /// <summary>Missing values emit structured diagnostics without disturbing following substitutions.</summary>
    [Fact]
    public void DiagnosticsRetainTheArgumentAndPattern()
    {
        var formatter = new MessageFormatter();
        var diagnostics = new List<MessageDiagnostic>();
        formatter.Diagnostic += diagnostics.Add;
        const string pattern = "{missing} and {known}";
        var output = formatter.FormatMessage(pattern, new Dictionary<string, object?> { ["known"] = "ok" },
            CultureInfo.InvariantCulture);
        Assert.Equal("{missing} and ok", output);
        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(MessageDiagnosticKind.MissingArgument, diagnostic.Kind);
        Assert.Equal(pattern, diagnostic.Pattern);
        Assert.Equal("missing", diagnostic.Argument);
        Assert.NotEmpty(diagnostic.Message);
    }

    /// <summary>Strict callers retain an exception policy and receive the same structured diagnostic.</summary>
    [Fact]
    public void StrictMissingArgumentsThrow()
    {
        var formatter = new MessageFormatter { MissingArguments = MissingArgumentPolicy.Throw };
        var diagnostics = new List<MessageDiagnostic>();
        formatter.Diagnostic += diagnostics.Add;
        Assert.Throws<VariableNotFoundException>(() => formatter.FormatMessage("{missing}",
            new Dictionary<string, object?>(), CultureInfo.InvariantCulture));
        Assert.Single(diagnostics);
    }

    /// <summary>Load validation rejects malformed or unsupported constructs without needing values.</summary>
    [Theory]
    [InlineData("{name")]
    [InlineData("{n, plural, one {one}}")]
    [InlineData("{g, select, other {{n, plural, one {one}}}}")]
    [InlineData("{n, plural, offset:-1 other {other}}")]
    [InlineData("{n, number, unknown}")]
    [InlineData("{n, unknown}")]
    [InlineData("{g, select, offset:1 other {other}}")]
    [InlineData("{n, plural, =NaN {bad} other {other}}")]
    [InlineData("{d, date, unknown}")]
    [InlineData("{d, time, unknown}")]
    public void InvalidPatternsAreDiagnosedAtLoad(string pattern)
    {
        var formatter = new MessageFormatter();
        var diagnostics = formatter.Validate(pattern);
        Assert.NotEmpty(diagnostics);
        Assert.All(diagnostics, diagnostic => Assert.Equal(MessageDiagnosticKind.InvalidPattern, diagnostic.Kind));
        Assert.Throws<MessageFormatterException>(() => formatter.Prepare(pattern));
    }

    /// <summary>A prepared nested pattern is valid without values and can be reused with different counts.</summary>
    [Fact]
    public void PreparedPatternsValidateBeforeUse()
    {
        var formatter = new MessageFormatter();
        const string pattern = "{n, plural, offset:1 =0 {none} one {one} other {# {name}}}";
        Assert.Empty(formatter.Validate(pattern));
        var prepared = formatter.Prepare(pattern);
        Assert.Equal(pattern, prepared.Pattern);
        Assert.Equal("2 files", prepared.Format(
            new Dictionary<string, object?> { ["n"] = 3, ["name"] = "files" }, CultureInfo.GetCultureInfo("en")));
        Assert.Equal("none", prepared.Format(
            new Dictionary<string, object?> { ["n"] = 0, ["name"] = "files" }, CultureInfo.GetCultureInfo("en")));
    }

    /// <summary>Declared numeric and date/time styles validate without supplying runtime values.</summary>
    [Theory]
    [InlineData("{n, number}")]
    [InlineData("{n, number, integer}")]
    [InlineData("{n, number, currency}")]
    [InlineData("{n, number, percent}")]
    [InlineData("{d, date}")]
    [InlineData("{d, date, short}")]
    [InlineData("{d, date, full}")]
    [InlineData("{d, time}")]
    [InlineData("{d, time, short}")]
    [InlineData("{d, time, medium}")]
    [InlineData("{n, plural, offset:1.5 other {other}}")]
    [InlineData("{n, plural, custom {custom} other {other}}")]
    public void SupportedStylesValidate(string pattern) => Assert.Empty(new MessageFormatter().Validate(pattern));

    /// <summary>Custom value formatters retain their ability to supply additional styles.</summary>
    [Fact]
    public void CustomStylesAreDeferredToTheirFormatter()
    {
        var formatter = new MessageFormatter(customValueFormatter: new CustomValueFormatters());
        Assert.Empty(formatter.Validate("{d, date, custom}"));
    }
}
