// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Unluau.Lifter.Expressions;

namespace Unluau.Lifter.Statements;

class StatementExpression(Expression expression) : Statement
{
    public Expression Expression { get; set; } = expression;

    public override void Write(Output output)
    {
        Expression.Write(output);
    }
}
