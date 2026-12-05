// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Unluau.Lifter.Expressions;

namespace Unluau.Lifter.Statements;

class StatementExpression : Statement
{
    public Expression Expression { get; set; }

    public StatementExpression(Expression expression)
        => Expression = expression;

    public override void Write(Output output)
    {
        Expression.Write(output);
    }
}
