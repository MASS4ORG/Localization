using System.IO;
using System.Xml;
using MASS4.Localization.Generator.Plural.Parsing;
using MASS4.Localization.Generator.Plural.SourceGeneration;
using Microsoft.CodeAnalysis;

namespace MASS4.Localization.Generator.Plural;

[Generator]
public class PluralLanguagesGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(static spc =>
        {
            // Not currently excluding any locales.
            var rules = GetRules(excludedLocales: []);
            var generator = new PluralRulesMetadataGenerator(rules);
            var sourceCode = generator.GenerateClass();

            spc.AddSource("PluralRulesMetadata.Generated.cs", sourceCode);
        });
    }

    static PluralRuleSet GetRules(string[] excludedLocales)
    {
        PluralRuleSet ruleIndex = new();
        foreach (var ruleset in new[] { "plurals.xml", "ordinals.xml" })
        {
            using var rulesStream = GetRulesContentStream(ruleset);
            var xml = new XmlDocument();
            xml.Load(rulesStream);

            var parser = new PluralParser(xml, excludedLocales);
            parser.ParseInto(ruleIndex);
        }

        return ruleIndex;
    }

    static Stream GetRulesContentStream(string cldrFileName)
    {
        return typeof(PluralLanguagesGenerator).Assembly
            .GetManifestResourceStream($"MASS4.Localization.Generator.data.{cldrFileName}");
    }
}
