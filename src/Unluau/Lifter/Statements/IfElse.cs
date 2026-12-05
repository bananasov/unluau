// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Unluau.Lifter.Expressions;

namespace Unluau.Lifter.Statements;

public sealed class IfElse(Expression condition, Block ifBody) : Statement
{
    public Expression Condition { get; } = condition;
    public Block IfBody { get; } = ifBody;
    public Statement? ElseBody { get; set; }

    public override void Write(Output output)
    {
        // Add null checks for Condition and IfBody
        if (Condition is null || IfBody is null)
        {
            output.WriteLine("-- [Unluau: Failed to decompile if statement - missing condition or body]");
            return;
        }

        output.Write("if ");
        Condition.Write(output);
        output.WriteLine(" then");

        IfBody.Write(output);

        if (ElseBody is { } elseBody)
        {
            bool elseBlock = elseBody is Block;

            output.Write("else");

            if (elseBlock)
                output.WriteLine();

            elseBody.Write(output);

            if (elseBlock)
                output.Write("end");
        }
        else
            output.Write("end");
    }
}
