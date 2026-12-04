using System.Globalization;
using MASS4.Localization.Formatting;

namespace MASS4.Localization.Tests.TestHelpers;

/// <summary>
///     Fake formatter used for testing.
/// </summary>
class FakeFormatter : IFormatter
{
    /// <summary>
    ///     What to return when <see cref="Format"/> is called.
    /// </summary>
    readonly string _formatResult;

    /// <summary>
    ///     Whether we should announce that we can format the input.
    /// </summary>
    bool _canFormat;

    /// <summary>
    ///     Initializes a new instance of the <see cref="FakeFormatter"/> class.
    /// </summary>
    /// <param name="canFormat">Whether to return <c>true</c> for <see cref="CanFormat"/>.</param>
    /// <param name="formatResult">The result to return.</param>
    public FakeFormatter(bool canFormat = false, string formatResult = "formatted")
    {
        _canFormat = canFormat;
        _formatResult = formatResult;
    }

    /// <inheritdoc />
    public bool VariableMustExist => false;

    /// <inheritdoc />
    public bool CanFormat(FormatterRequest request) => _canFormat;

    /// <summary>
    ///     Sets the value of what <see cref="CanFormat"/> returns.
    /// </summary>
    /// <param name="value"></param>
    public void SetCanFormat(bool value) => _canFormat = value;

    /// <inheritdoc />
    public string Format(
        CultureInfo culture,
        FormatterRequest request,
        IReadOnlyDictionary<string, object?> args,
        object? value,
        IMessageFormatter messageFormatter) =>
        _formatResult;
}
