using System.Text;
using MASS4.Localization.Generator.Plural.Parsing.AST;
using MASS4.Localization.Generator.Plural.SourceGeneration;

namespace MASS4.Localization.Tests.MetadataGenerator;

/// <summary>Every CLDR operand is mapped to its own runtime field, and unsupported AST nodes fail explicitly.</summary>
public class OperandGenerationTests
{
    /// <summary>The generator keeps integer/fraction/exponent operands distinct.</summary>
    [Theory]
    [InlineData(OperandSymbol.AbsoluteValue, "N")]
    [InlineData(OperandSymbol.IntegerDigits, "I")]
    [InlineData(OperandSymbol.VisibleFractionDigitNumber, "V")]
    [InlineData(OperandSymbol.VisibleFractionDigitNumberWithoutTrailingZeroes, "W")]
    [InlineData(OperandSymbol.VisibleFractionDigits, "F")]
    [InlineData(OperandSymbol.VisibleFractionDigitsWithoutTrailingZeroes, "T")]
    [InlineData(OperandSymbol.ExponentC, "C")]
    [InlineData(OperandSymbol.ExponentE, "E")]
    public void OperandsRemainDistinct(OperandSymbol operand, string field) =>
        Assert.Contains("context." + field + " == 1", Generate(new VariableOperand(operand), new NumberOperand(1)));

    /// <summary>Unknown operand values cannot silently generate a different CLDR operation.</summary>
    [Fact]
    public void UnsupportedNodesAreRejected()
    {
        Assert.Throws<InvalidOperationException>(() =>
            Generate(new VariableOperand((OperandSymbol)int.MaxValue), new NumberOperand(1)));
        Assert.Throws<InvalidOperationException>(() => Generate(new UnknownLeft(), new NumberOperand(1)));
        Assert.Throws<InvalidOperationException>(() =>
            Generate(new VariableOperand(OperandSymbol.IntegerDigits), new UnknownRight()));
    }

    static string Generate(ILeftOperand left, IRightOperand right)
    {
        var rule = new PluralRule(["en"],
            [new Condition("one", "", [new OrCondition([new Operation(left, Relation.Equals, [right])])])]);
        var builder = new StringBuilder();
        new RuleGenerator(rule).WriteTo(builder, 0);
        return builder.ToString();
    }

    sealed class UnknownLeft : ILeftOperand;
    sealed class UnknownRight : IRightOperand;
}
