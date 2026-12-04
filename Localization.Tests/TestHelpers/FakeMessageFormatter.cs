using System.Globalization;

namespace MASS4.Localization.Tests.TestHelpers;

/// <summary>
///     Used for testing. Will just pass through the input pattern.
/// </summary>
class FakeMessageFormatter : IMessageFormatter
{
    public CustomValueFormatter? CustomValueFormatter { get; set; }

    public string FormatMessage(string pattern, IReadOnlyDictionary<string, object?> argsMap, CultureInfo? culture = null) => pattern;

    public string FormatMessage(string pattern, object args) => pattern;
}
