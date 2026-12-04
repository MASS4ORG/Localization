using System;
using System.Text;
using MASS4.Localization.Generator.Plural.Parsing.AST;

namespace MASS4.Localization.Generator.Plural.SourceGeneration;

public class RuleGenerator
{
    readonly PluralRule _rule;
    int _innerIndent;

    public RuleGenerator(PluralRule rule)
    {
        _rule = rule;
        _innerIndent = 0;
    }

    public void WriteTo(StringBuilder builder, int indent)
    {
        foreach (var condition in _rule.Conditions)
        {
            WriteNext(condition, builder, indent);
        }

        WriteOther(builder, indent);
    }

    void WriteOther(StringBuilder builder, int indent)
    {
        WriteLine(builder, "return \"other\";", indent);
    }

    void WriteNext(Condition condition, StringBuilder builder, int indent)
    {
        if (condition.OrConditions.Count > 0)
        {
            builder.Append(' ', _innerIndent + indent);
            builder.Append("if (");

            for (var orIdx = 0; orIdx < condition.OrConditions.Count; orIdx++)
            {
                var orCondition = condition.OrConditions[orIdx];
                var orIsLast = orIdx == condition.OrConditions.Count - 1;

                WriteOrCondition(builder, orCondition);

                if (!orIsLast)
                {
                    builder.Append(" || ");
                }
            }

            builder.Append(")\n");

            _innerIndent += 4;
            WriteLine(builder, $"return \"{condition.Count}\";", indent);
            _innerIndent -= 4;

            WriteLine(builder, string.Empty, indent);
        }
        else
        {
            throw new InvalidOperationException("Expected to have at least one or condition, but got none");
        }
    }

    void WriteOrCondition(StringBuilder builder, OrCondition orCondition)
    {
        for (var andIdx = 0; andIdx < orCondition.AndConditions.Count; andIdx++)
        {
            var andIsLast = andIdx == orCondition.AndConditions.Count - 1;
            var andCondition = orCondition.AndConditions[andIdx];
            builder.Append('(');

            for (var innerOrIdx = 0; innerOrIdx < andCondition.OperandRight.Count; innerOrIdx++)
            {
                var isLast = innerOrIdx == andCondition.OperandRight.Count - 1;

                var leftVariable = RenderLeft(andCondition.OperandLeft);
                var line = RenderRight(andCondition, andCondition.OperandRight[innerOrIdx], leftVariable);

                builder.Append(line);

                if (!isLast)
                {
                    builder.Append(andCondition.Relation == Relation.Equals ? " || " : " && ");
                }
            }
            builder.Append(')');

            if (!andIsLast)
            {
                builder.Append(" && ");
            }
        }
    }

    static string RenderLeft(ILeftOperand operand) => operand switch
    {
        VariableOperand variable => $"context.{OperandToVariable(variable.Operand)}",
        ModuloOperand modulo => $"context.{OperandToVariable(modulo.Operand)} % {modulo.ModValue}",
        _ => throw new InvalidOperationException($"Unknown operation {operand.GetType()}"),
    };

    static string RenderRight(Operation condition, IRightOperand operand, string left) => operand switch
    {
        RangeOperand range => RenderRange(range, condition.Relation, condition.OperandLeft, left),
        NumberOperand number => condition.Relation == Relation.Equals
            ? $"{left} == {number.Number}" : $"{left} != {number.Number}",
        _ => throw new InvalidOperationException($"Unknown right operand {operand.GetType()}"),
    };

    static string RenderRange(RangeOperand range, Relation relation, ILeftOperand operand, string left)
    {
        var integerOnly = operand is VariableOperand { Operand: OperandSymbol.AbsoluteValue }
            or ModuloOperand { Operand: OperandSymbol.AbsoluteValue };
        if (relation == Relation.Equals)
        {
            var bounds = $"{left} >= {range.Start} && {left} <= {range.End}";
            return integerOnly ? $"{left} % 1 == 0 && {bounds}" : bounds;
        }

        var outside = $"{left} < {range.Start} || {left} > {range.End}";
        return integerOnly ? $"({left} % 1 != 0 || {outside})" : $"({outside})";
    }

    static char OperandToVariable(OperandSymbol operand)
    {
        return operand switch
        {
            OperandSymbol.AbsoluteValue => 'N',
            OperandSymbol.IntegerDigits => 'I',
            OperandSymbol.VisibleFractionDigitNumber => 'V',
            OperandSymbol.VisibleFractionDigitNumberWithoutTrailingZeroes => 'W',
            OperandSymbol.VisibleFractionDigits => 'F',
            OperandSymbol.VisibleFractionDigitsWithoutTrailingZeroes => 'T',
            OperandSymbol.ExponentC => 'C',
            OperandSymbol.ExponentE => 'E',
            _ => throw new InvalidOperationException($"Unknown variable {operand}")
        };
    }

    void WriteLine(StringBuilder builder, string value, int indent)
    {
        builder.Append(' ', indent + _innerIndent);
        builder.Append(value).Append('\n');
    }
}
