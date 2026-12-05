// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Unluau.Lifter.Expressions;

namespace Unluau.Lifter.Statements;

public sealed class Assignment(Expression variable, Expression value) : Statement
{
    public Expression Variable { get; } = variable;
    public Expression Value { get; } = value;

    public override void Write(Output output)
    {
        // Add null checks
        if (Variable is null || Value is null)
        {
            output.Write("-- [Unluau: Failed to decompile assignment]");
            return;
        }

        if (Value is LocalExpression { Expression: Closure closure })
        {
            output.Write("function ");
            Variable.Write(output);

            closure.Write(output);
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
