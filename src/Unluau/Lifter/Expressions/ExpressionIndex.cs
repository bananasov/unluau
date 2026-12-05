// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Lifter.Expressions;

public class ExpressionIndex(Expression expression, Expression index) : Expression
{
    public Expression Expression { get; set; } = expression;
    public Expression Index { get; set; } = index;

    public override void Write(Output output)
    {
        Expression.Write(output);

        output.Write("[");
        Index.Write(output);
        output.Write("]");
    }
}
