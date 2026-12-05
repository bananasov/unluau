// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Lifter.Expressions;

public sealed class FunctionCall(Expression function, IList<Expression> arguments) : Expression
{
    public Expression Function { get; } = function;
    public IList<Expression> Arguments { get; } = arguments;

    public override void Write(Output output)
    {
        Function.Write(output);
        output.Write("(");

        bool first = true;

        foreach (Expression argument in Arguments)
        {
            if (argument is null)
                continue;

            if (!first)
                output.Write(", ");
            else
                first = false;

            argument.Write(output);
        }

        output.Write(")");
    }

    public override string[] GetNames()
    {
        string[] names = Function.GetNames();

        foreach (Expression expression in Arguments)
        {
            // Null arguments and locals without a value contribute no names
            if (expression is LocalExpression { Expression: { } inner })
                names = [.. names, .. inner.GetNames()];
        }

        return names;
    }
}
