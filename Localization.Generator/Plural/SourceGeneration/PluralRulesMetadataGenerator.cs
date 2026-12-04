using System.Linq;
using System.Text;
using MASS4.Localization.Generator.Plural.Parsing;

namespace MASS4.Localization.Generator.Plural.SourceGeneration;

public class PluralRulesMetadataGenerator
{
    readonly PluralRuleSet _rules;
    readonly StringBuilder _sb;
    int _indent;

    public PluralRulesMetadataGenerator(PluralRuleSet rules)
    {
        _rules = rules;
        _sb = new StringBuilder();
    }

    public string GenerateClass()
    {
        WriteLine("#nullable enable");
        WriteLine("using System;");
        WriteLine("using System.Collections.Generic;");
        WriteLine("using System.Diagnostics.CodeAnalysis;");

        WriteLine("namespace MASS4.Localization.Formatting.Formatters");
        WriteLine("{");
        AddIndent();

        WriteLine("internal static partial class PluralRulesMetadata");
        WriteLine("{");
        AddIndent();

        // Export a constant for the normalized root locale to match the logic we're using internally.
        // This way the rest of the lib's locale chaining can continue to work if we swap out
        // normalization internally.
        WriteLine($"public static readonly string RootLocale = \"{PluralRuleSet.RootLocale}\";");

        // Generate a method for each unique rule, by index, that chooses the plural form
        // for a given input source number (the PluralContext) according to that rule.
        var uniqueRules = _rules.UniqueRules;
        for (var ruleIdx = 0; ruleIdx < uniqueRules.Count; ruleIdx++)
        {
            var rule = uniqueRules[ruleIdx];
            var ruleGenerator = new RuleGenerator(rule);

            WriteLine($"private static string Rule{ruleIdx}(PluralContext context)");
            WriteLine("{");
            AddIndent();

            ruleGenerator.WriteTo(_sb, _indent);

            DecreaseIndent();
            WriteLine("}");
            WriteLine(string.Empty);
        }

        // The CLDR categories of each unique rule in canonical order (the XML order, then "other").
        WriteLine("private static readonly IReadOnlyList<string>[] RuleCategories = new IReadOnlyList<string>[]");
        WriteLine("{");
        AddIndent();
        foreach (var rule in uniqueRules)
        {
            var names = rule.Conditions.Select(condition => $"\"{condition.Count}\"").Append("\"other\"");
            WriteLine($"Array.AsReadOnly(new[] {{ {string.Join(", ", names)} }}),");
        }

        DecreaseIndent();
        WriteLine("};");
        WriteLine(string.Empty);

        // Generate a static lookup dictionary of locale (case-insensitive) to LocalePluralizers for that locale.
        // e.g.,
        // en -> {
        //     Cardinal = Rule0,
        //     Ordinal = Rule1,
        // },
        // [etc for other locales, with some null values for unmapped locales]
        WriteLine("private static readonly Dictionary<string, LocalePluralizers> Pluralizers = new(StringComparer.OrdinalIgnoreCase)");
        WriteLine("{");
        AddIndent();

        foreach (var kvp in _rules.RuleIndicesByLocale)
        {
            var locale = kvp.Key;

            // When index is defined, we want "Rule#" as a reference to the delegate generated above;
            // otherwise we want null.
            var cardinalIdx = kvp.Value.CardinalRuleIndex;
            var ordinalIdx = kvp.Value.OrdinalRuleIndex;
            var cardinalValue = cardinalIdx is not null ? $"Rule{cardinalIdx}" : "null";
            var ordinalValue = ordinalIdx is not null ? $"Rule{ordinalIdx}" : "null";

            var cardinalCategories = cardinalIdx is not null ? $"RuleCategories[{cardinalIdx}]" : "null";
            var ordinalCategories = ordinalIdx is not null ? $"RuleCategories[{ordinalIdx}]" : "null";

            WriteLine($"{{\"{locale}\", new LocalePluralizers(Cardinal: {cardinalValue}, Ordinal: {ordinalValue}, "
                + $"CardinalCategories: {cardinalCategories}, OrdinalCategories: {ordinalCategories})}},");
        }

        DecreaseIndent();
        WriteLine("};");
        WriteLine(string.Empty);

        // Finally generate our public API to the rest of the library, that takes a locale and pluralType
        // and tries to retrieve an appropriate localizer to map an input source number to the form for the request.
        WriteLine("public static partial bool TryGetCardinalRuleByLocale(string locale, [NotNullWhen(true)] out ContextPluralizer? contextPluralizer)");
        WriteLine("{");
        AddIndent();

        WriteLine("if (!Pluralizers.TryGetValue(locale, out var pluralizersForLocale))");
        WriteLine("{");
        AddIndent();
        WriteLine("contextPluralizer = null;");
        WriteLine("return false;");
        DecreaseIndent();
        WriteLine("}");
        WriteLine("contextPluralizer = pluralizersForLocale.Cardinal;");
        WriteLine("return contextPluralizer != null;");

        DecreaseIndent();
        WriteLine("}");
        WriteLine(string.Empty);

        // Repeat the above for ordinal rules.
        WriteLine("public static partial bool TryGetOrdinalRuleByLocale(string locale, [NotNullWhen(true)] out ContextPluralizer? contextPluralizer)");
        WriteLine("{");
        AddIndent();

        WriteLine("if (!Pluralizers.TryGetValue(locale, out var pluralizersForLocale))");
        WriteLine("{");
        AddIndent();
        WriteLine("contextPluralizer = null;");
        WriteLine("return false;");
        DecreaseIndent();
        WriteLine("}");
        WriteLine("contextPluralizer = pluralizersForLocale.Ordinal;");
        WriteLine("return contextPluralizer != null;");

        DecreaseIndent();
        WriteLine("}");
        WriteLine(string.Empty);

        // Category lists of the same rules, for consumers that validate translator tables.
        WriteCategoriesLookup("Cardinal");
        WriteLine(string.Empty);
        WriteCategoriesLookup("Ordinal");

        // Generate the helper record and then clean up.
        WriteLine(string.Empty);
        WriteLine("private record LocalePluralizers(ContextPluralizer? Cardinal, ContextPluralizer? Ordinal, "
            + "IReadOnlyList<string>? CardinalCategories, IReadOnlyList<string>? OrdinalCategories);");

        DecreaseIndent();
        WriteLine("}");

        DecreaseIndent();
        WriteLine("}");

        return _sb.ToString();
    }

    void WriteCategoriesLookup(string kind)
    {
        WriteLine($"public static partial bool Try{kind}CategoriesByLocale(string locale, "
            + "[NotNullWhen(true)] out IReadOnlyList<string>? categories)");
        WriteLine("{");
        AddIndent();
        WriteLine("if (!Pluralizers.TryGetValue(locale, out var pluralizersForLocale))");
        WriteLine("{");
        AddIndent();
        WriteLine("categories = null;");
        WriteLine("return false;");
        DecreaseIndent();
        WriteLine("}");
        WriteLine($"categories = pluralizersForLocale.{kind}Categories;");
        WriteLine("return categories != null;");
        DecreaseIndent();
        WriteLine("}");
    }

    void AddIndent() => _indent += 4;
    void DecreaseIndent() => _indent -= 4;

    void WriteLine(string line)
    {
        _sb.Append(' ', _indent);
        _sb.Append(line).Append('\n');
    }
}
