// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Unluau.Lifter.Expressions;

namespace Unluau.Lifter.Statements;

public class WhileLoop(Expression condition, Block body) : Statement
{
    public Expression Condition { get; set; } = condition;
    public Block Body { get; set; } = body;

    public override void Write(Output output)
    {
        output.Write("while ");
        Condition.Write(output);
        output.WriteLine(" do");

        Body.Write(output);

        output.Write("end");
    }
}
