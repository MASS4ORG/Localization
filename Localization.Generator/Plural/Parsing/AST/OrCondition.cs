using System.Collections.Generic;

namespace MASS4.Localization.Generator.Plural.Parsing.AST;

public class OrCondition
{
    public OrCondition(IReadOnlyList<Operation> andConditions)
    {
        AndConditions = andConditions;
    }

    public IReadOnlyList<Operation> AndConditions { get; }
}
