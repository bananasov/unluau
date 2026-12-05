// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Lifter.Expressions;

public sealed class LocalExpression(Expression expression, Declaration decleration) : Expression
{
    public Expression Expression { get; } = expression;
    public Declaration Decleration { get; set; } = decleration;

    public override void Write(Output output)
    {
        if (Decleration.Referenced != 1)
            output.Write(Decleration.Name);
        else if (Expression is not null)
        {
            if (Expression is Closure)
                output.Write("function");

            Expression.Write(output);
        }
        else
            output.Write(Decleration.Name);
    }

    public override string[] GetNames()
        => Expression is null ? [Decleration.Name] : Expression.GetNames();
}
