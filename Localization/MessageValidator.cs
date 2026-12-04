using MASS4.Localization.Formatting;
using MASS4.Localization.Formatting.Formatters;
using MASS4.Localization.Parsing;

namespace MASS4.Localization;

/// <summary>Validates syntax and reachable branch patterns without requiring runtime argument values.</summary>
static class MessageValidator
{
    internal static IReadOnlyList<MessageDiagnostic> Validate(IFormatterRequestCollection requests,
        MessageFormatter formatter)
    {
        var diagnostics = new List<MessageDiagnostic>();
        foreach (var request in requests)
        {
            var function = formatter.Formatters.GetFormatter(request);
            if (function is PluralFormatter or SelectFormatter)
            {
                diagnostics.AddRange(ValidateSelector((BaseFormatter)function, request, formatter));
            }
            else
            {
                ValidateStyle(function, request, formatter);
            }
        }

        return diagnostics;
    }

    static IReadOnlyList<MessageDiagnostic> ValidateSelector(BaseFormatter function, FormatterRequest request,
        MessageFormatter formatter)
    {
        var arguments = function.ParseArguments(request);
        var branches = arguments.KeyedBlocks.ToList();
        if (!branches.Any(branch => branch.Key == "other"))
        {
            throw new MessageFormatterException("A selector requires an other branch.");
        }

        ValidateExtensions(function, arguments.Extensions);
        var diagnostics = new List<MessageDiagnostic>();
        foreach (var branch in branches)
        {
            if (function is PluralFormatter)
            {
                ValidatePluralKey(branch.Key);
            }

            diagnostics.AddRange(formatter.Validate(branch.BlockText));
        }

        return diagnostics;
    }

    static void ValidateExtensions(BaseFormatter function, IEnumerable<FormatterExtension> extensions)
    {
        foreach (var extension in extensions)
        {
            if (function is not PluralFormatter || extension.Extension != "offset")
            {
                throw new MessageFormatterException("Unsupported selector extension.");
            }

            if (MessageNumber.Parse(extension.Value.Trim().TrimEnd(',')).Value < 0)
            {
                throw new MessageFormatterException("A plural offset must be nonnegative.");
            }
        }
    }

    static void ValidateStyle(IFormatter function, FormatterRequest request, MessageFormatter formatter)
    {
        if (formatter.CustomValueFormatter is null && !HasSupportedStyle(function, request.FormatterArguments))
        {
            throw new UnsupportedFormatStyleException(request.Variable, request.FormatterName!,
                request.FormatterArguments ?? string.Empty);
        }
    }

    static void ValidatePluralKey(string key)
    {
        if (key.StartsWith('='))
        {
            _ = MessageNumber.Parse(key.AsSpan(1));
        }
    }

    static bool HasSupportedStyle(IFormatter formatter, string? style) => formatter switch
    {
        NumberFormatter => style is null or "" or "integer" or "currency" or "percent",
        DateFormatter => style is null or "" or "short" or "full",
        TimeFormatter => style is null or "" or "short" or "medium",
        _ => true,
    };
}
