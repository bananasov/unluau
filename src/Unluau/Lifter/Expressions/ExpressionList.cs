// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Lifter.Expressions;

public sealed class ExpressionList(int count) : Expression
{
    public IList<Expression?> Expressions { get; } = [with(count)];

    public void Append(Expression? expression)
        => Expressions.Add(expression);

    public override void Write(Output output)
    {
        for (int i = 0; i < Expressions.Count; ++i)
        {
            if (Expressions[i] is not { } expression)
                continue;

            if (i != 0)
                output.Write(", ");

            expression.Write(output);
        }
    }
}
