using MASS4.Localization.Generator.Plural.Parsing;
using MASS4.Localization.Generator.Plural.Parsing.AST;
using MASS4.Localization.Generator.Plural.SourceGeneration;

namespace MASS4.Localization.Tests.MetadataGenerator;

public class PluralMetadataClassGeneratorTests
{
    [Fact]
    public void CanGenerateClassFromRules()
    {
        var rules = new[]
        {
            new PluralRule(["root", "en", "uk"],
                new[]
                {
                    new Condition("one", string.Empty, new []
                    {
                        new OrCondition(new[]
                        {
                            new Operation(new VariableOperand(OperandSymbol.AbsoluteValue), Relation.Equals, new[] {new NumberOperand(3) })
                        })
                    })
                }),
            new PluralRule(["root", "en", "pt_PT"],
                new[]
                {
                    new Condition("many", string.Empty, new []
                    {
                        new OrCondition(new[]
                        {
                            new Operation(new VariableOperand(OperandSymbol.AbsoluteValue), Relation.Equals, new[] {new NumberOperand(120) })
                        })
                    })
                }),
        };

        var ruleSet = new PluralRuleSet();
        ruleSet.Add("cardinal", rules[0]);
        ruleSet.Add("ordinal", rules[1]);

        var generator = new PluralRulesMetadataGenerator(ruleSet);

        var actual = generator.GenerateClass();

        var expected = @"
#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
namespace MASS4.Localization.Formatting.Formatters
{
    internal static partial class PluralRulesMetadata
    {
        public static readonly string RootLocale = ""root"";
        private static string Rule0(PluralContext context)
        {
            if ((context.N == 3))
                return ""one"";
            
            return ""other"";
        }
        
        private static string Rule1(PluralContext context)
        {
            if ((context.N == 120))
                return ""many"";
            
            return ""other"";
        }
        
        private static readonly IReadOnlyList<string>[] RuleCategories = new IReadOnlyList<string>[]
        {
            Array.AsReadOnly(new[] { ""one"", ""other"" }),
            Array.AsReadOnly(new[] { ""many"", ""other"" }),
        };
        
        private static readonly Dictionary<string, LocalePluralizers> Pluralizers = new(StringComparer.OrdinalIgnoreCase)
        {
            {""root"", new LocalePluralizers(Cardinal: Rule0, Ordinal: Rule1, CardinalCategories: RuleCategories[0], OrdinalCategories: RuleCategories[1])},
            {""en"", new LocalePluralizers(Cardinal: Rule0, Ordinal: Rule1, CardinalCategories: RuleCategories[0], OrdinalCategories: RuleCategories[1])},
            {""uk"", new LocalePluralizers(Cardinal: Rule0, Ordinal: null, CardinalCategories: RuleCategories[0], OrdinalCategories: null)},
            {""pt-PT"", new LocalePluralizers(Cardinal: null, Ordinal: Rule1, CardinalCategories: null, OrdinalCategories: RuleCategories[1])},
            {""pt_PT"", new LocalePluralizers(Cardinal: null, Ordinal: Rule1, CardinalCategories: null, OrdinalCategories: RuleCategories[1])},
        };
        
        public static partial bool TryGetCardinalRuleByLocale(string locale, [NotNullWhen(true)] out ContextPluralizer? contextPluralizer)
        {
            if (!Pluralizers.TryGetValue(locale, out var pluralizersForLocale))
            {
                contextPluralizer = null;
                return false;
            }
            contextPluralizer = pluralizersForLocale.Cardinal;
            return contextPluralizer != null;
        }
        
        public static partial bool TryGetOrdinalRuleByLocale(string locale, [NotNullWhen(true)] out ContextPluralizer? contextPluralizer)
        {
            if (!Pluralizers.TryGetValue(locale, out var pluralizersForLocale))
            {
                contextPluralizer = null;
                return false;
            }
            contextPluralizer = pluralizersForLocale.Ordinal;
            return contextPluralizer != null;
        }
        
        public static partial bool TryCardinalCategoriesByLocale(string locale, [NotNullWhen(true)] out IReadOnlyList<string>? categories)
        {
            if (!Pluralizers.TryGetValue(locale, out var pluralizersForLocale))
            {
                categories = null;
                return false;
            }
            categories = pluralizersForLocale.CardinalCategories;
            return categories != null;
        }
        
        public static partial bool TryOrdinalCategoriesByLocale(string locale, [NotNullWhen(true)] out IReadOnlyList<string>? categories)
        {
            if (!Pluralizers.TryGetValue(locale, out var pluralizersForLocale))
            {
                categories = null;
                return false;
            }
            categories = pluralizersForLocale.OrdinalCategories;
            return categories != null;
        }
        
        private record LocalePluralizers(ContextPluralizer? Cardinal, ContextPluralizer? Ordinal, IReadOnlyList<string>? CardinalCategories, IReadOnlyList<string>? OrdinalCategories);
    }
}
".TrimStart();

        Assert.Equal(expected.ReplaceLineEndings("\n"), actual);
    }
}
