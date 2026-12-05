// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Unluau.Lifter.Expressions;

namespace Unluau.Lifter.Statements;

public sealed class ForLoopGeneric(List<Declaration> variables, ExpressionList values, Block body) : Statement
{
    public List<Declaration> Variables { get; } = variables;
    public ExpressionList Values { get; } = values;
    public Block Body { get; } = body;

    public override void Write(Output output)
    {
        output.Write("for ");
        output.Write(string.Join(", ", Variables.Select(static variable => variable.Name)));
        output.Write(" in ");
        Values.Write(output);
        output.WriteLine(" do");

        Body.Write(output);
        output.Write("end");
    }
}
