// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Lifter.Expressions;

public sealed class ExpressionIndex(Expression expression, Expression index) : Expression
{
    public Expression Expression { get; } = expression;
    public Expression Index { get; } = index;

    public override string[] GetNames() => [.. Expression.GetNames(), .. Index.GetNames()];

    public override void Write(Output output)
    {
        Expression.Write(output);
        output.Write("[");
        Index.Write(output);
        output.Write("]");
    }
}
