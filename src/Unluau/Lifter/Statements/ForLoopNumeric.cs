// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Unluau.Lifter.Expressions;

namespace Unluau.Lifter.Statements;

public class ForLoopNumeric(Assignment variable, Expression limit, Expression step, Block body) : Statement
{
    public Assignment Variable { get; set; } = variable;
    public Expression Limit { get; set; } = limit;
    public Expression Step { get; set; } = step;
    public Block Body { get; set; } = body;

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
