// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0


using Unluau.Lifter.Expressions;

namespace Unluau.Lifter.Statements;

public class Assignment : Statement
{
    public Expression Variable { get; private set; }
    public Expression Value { get; private set; }

    public Assignment(Expression variable, Expression value)
    {
        Variable = variable;
        Value = value;
    }

    public override void Write(Output output)
    {
        // Add null checks
        if (Variable == null || Value == null)
        {
            output.Write("-- [Unluau: Failed to decompile assignment]");
            return;
        }

        if (Value is LocalExpression && ((LocalExpression)Value).Expression is Closure)
        {
            output.Write("function ");
            Variable.Write(output);

            ((LocalExpression)Value).Expression.Write(output);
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
