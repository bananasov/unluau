// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Unluau.Utilities;

namespace Unluau.Lifter.Expressions;

public sealed class UnaryExpression(Expression expression, UnaryExpression.UnaryOperation operation) : Expression
{
    public enum UnaryOperation
    {
        Not,
        Len,
        Minus
    }

    public UnaryOperation Operation { get; } = operation;
    public Expression Expression { get; } = expression;

    public override void Write(Output output)
    {
        output.Write(UnaryOperationString(Operation));

        if (Operation is UnaryOperation.Not)
            output.Write(" ");

        Expression.Write(output);
    }

    public static string UnaryOperationString(UnaryOperation operation) => operation switch
    {
        UnaryOperation.Len => "#",
        UnaryOperation.Minus => "-",
        UnaryOperation.Not => "not",
        _ => throw new DecompilerException(Stage.Lifter, "'UnaryOperationString' recieved unhandled operation type"),
    };
}
