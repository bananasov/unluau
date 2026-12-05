// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Unluau.Lifter.Expressions;

namespace Unluau.Lifter.Statements;

public sealed class WhileLoop(Expression condition, Block body) : Statement
{
    public Expression Condition { get; } = condition;
    public Block Body { get; } = body;

    public override void Write(Output output)
    {
        output.Write("while ");
        Condition.Write(output);
        output.WriteLine(" do");

        Body.Write(output);

        output.Write("end");
    }
}
