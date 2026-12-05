// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Unluau.Lifter.Expressions;

namespace Unluau.Lifter.Statements;

public class Return : Statement
{
    public IList<Expression> Expressions { get; protected set; }

    public Return(IList<Expression> expressions)
        => Expressions = expressions;

    public Return()
        : this(new List<Expression>())
    { }

    public override void Write(Output output)
    {
        output.Write("return");

        if (Expressions != null && Expressions.Count > 0)
        {
            output.Write(" ");
            bool first = true;

            foreach (Expression expression in Expressions)
            {
                if (!first)
                    output.Write(", ");

                if (expression == null)
                    output.Write("nil");
                else
                    expression.Write(output);

                first = false;
            }
        }
    }
}
