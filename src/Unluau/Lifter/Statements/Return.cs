// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Unluau.Lifter.Expressions;

namespace Unluau.Lifter.Statements;

public sealed class Return(IList<Expression> expressions) : Statement
{
    public IList<Expression> Expressions { get; } = expressions;

    public Return()
        : this([])
    { }

    public override void Write(Output output)
    {
        output.Write("return");

        if (Expressions.Count > 0)
        {
            output.Write(" ");
            bool first = true;

            foreach (Expression expression in Expressions)
            {
                if (!first)
                    output.Write(", ");

                if (expression is null)
                    output.Write("nil");
                else
                    expression.Write(output);

                first = false;
            }
        }
    }
}
