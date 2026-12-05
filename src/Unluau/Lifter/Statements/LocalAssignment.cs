// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Unluau.Lifter.Expressions;

namespace Unluau.Lifter.Statements;

public sealed class LocalAssignment : Statement
{
    public Expression Expression { get; }
    public Expression Value { get; }

    public LocalAssignment(LocalExpression expression)
    {
        Expression = expression;
        Value = expression.Expression;
    }

    public LocalAssignment(Expression expression, Expression value)
    {
        Expression = expression;
        Value = value;
    }

    public bool TryGetVariable(out LocalExpression variable)
    {
        if (Expression is LocalExpression local)
        {
            variable = local;
            return true;
        }

        variable = null!;
        return false;
    }

    public bool TryGetVariables(out ExpressionList variable)
    {
        if (Expression is ExpressionList list)
        {
            variable = list;
            return true;
        }

        variable = null!;
        return false;
    }

    public override void Write(Output output)
    {
        // Add null checks
        if (Expression is null || Value is null)
        {
            output.Write("-- [Unluau: Failed to decompile local assignment]");
            return;
        }

        output.Write("local ");

        if (Value is Closure closure)
        {
            output.Write("function ");
            Expression.Write(output);
            closure.Write(output);
            output.WriteLine();
        }
        else
        {
            Expression.Write(output);
            output.Write(" = ");
            Value.Write(output);
        }
    }
}
