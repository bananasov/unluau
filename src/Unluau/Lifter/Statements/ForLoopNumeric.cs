// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Unluau.Lifter.Expressions;

namespace Unluau.Lifter.Statements;

public sealed class ForLoopNumeric(Assignment variable, Expression limit, Expression step, Block body) : Statement
{
    public Assignment Variable { get; } = variable;
    public Expression Limit { get; } = limit;
    public Expression Step { get; } = step;
    public Block Body { get; } = body;

    public override void Write(Output output)
    {
        output.Write("for ");
        Variable.Write(output);
        output.Write(", ");
        Limit.Write(output);
        output.Write(", ");
        Step.Write(output);
        output.WriteLine(" do");
        Body.Write(output);
        output.Write("end");
    }
}
