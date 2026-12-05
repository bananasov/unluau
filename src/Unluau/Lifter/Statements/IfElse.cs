// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Unluau.Lifter.Expressions;

namespace Unluau.Lifter.Statements;

public class IfElse(Expression condition, Block ifBody) : Statement
{
    public Expression Condition { get; set; } = condition;
    public Block IfBody { get; set; } = ifBody;
    public Statement ElseBody { get; set; } = null;

    public override void Write(Output output)
    {
        // Add null checks for Condition and IfBody
        if (Condition == null || IfBody == null)
        {
            output.WriteLine("-- [Unluau: Failed to decompile if statement - missing condition or body]");
            return;
        }

        output.Write("if ");
        Condition.Write(output);
        output.WriteLine(" then");

        IfBody.Write(output);

        if (ElseBody != null)
        {
            bool elseBlock = ElseBody is Block;

            output.Write("else");

            if (elseBlock)
                output.WriteLine();

            ElseBody.Write(output);

            if (elseBlock)
                output.Write("end");
        }
        else
            output.Write("end");
    }
}
