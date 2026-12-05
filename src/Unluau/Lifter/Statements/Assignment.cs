// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0


using Unluau.Lifter.Expressions;

namespace Unluau.Lifter.Statements;

public class Assignment(Expression variable, Expression value) : Statement
{
    public Expression Variable { get; private set; } = variable;
    public Expression Value { get; private set; } = value;

    public override void Write(Output output)
    {
        // Add null checks
        if (Variable == null || Value == null)
        {
            output.Write("-- [Unluau: Failed to decompile assignment]");
            return;
        }

        if (Value is LocalExpression expression && expression.Expression is Closure)
        {
            output.Write("function ");
            Variable.Write(output);

            expression.Expression.Write(output);
            output.WriteLine();
        }
        else
        {
            Variable.Write(output);
            output.Write(" = ");
            Value.Write(output);
        }
    }
}
