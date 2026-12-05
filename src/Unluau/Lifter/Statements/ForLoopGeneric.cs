// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Unluau.Lifter.Expressions;

namespace Unluau.Lifter.Statements;

public class ForLoopGeneric(List<Decleration> variables, ExpressionList values, Block body) : Statement
{
    public List<Decleration> Variables { get; set; } = variables;
    public ExpressionList Values { get; set; } = values;
    public Block Body { get; set; } = body;

    public override void Write(Output output)
    {
        output.Write("for ");

        bool first = true;

        foreach (var decl in Variables)
        {
            if (!first)
            {
                output.Write(", ");
            }

            output.Write($"{decl.Name}");

            first = false;
        }

        output.Write(" in ");
        Values.Write(output);
        output.WriteLine(" do");

        Body.Write(output);
        output.Write("end");
    }
}
