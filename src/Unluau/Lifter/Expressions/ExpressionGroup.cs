// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Lifter.Expressions;

public class ExpressionGroup(Expression expression) : Expression
{
    public Expression Expression { get; set; } = expression;

    public override void Write(Output output)
    {
        output.Write("(");
        Expression.Write(output);
        output.Write(")");
    }

    public override string[] GetNames()
    {
        return Expression.GetNames();
    }
}
