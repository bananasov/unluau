// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Lifter.Expressions;

public sealed class NameIndex(Expression expression, string name, bool isSelf = false) : Expression
{
    public Expression Expression { get; set; } = expression;
    public string Name { get; } = name;
    public bool IsSelf { get; } = isSelf;

    public override void Write(Output output)
    {
        // Add null check
        if (Expression is null)
        {
            output.Write("nil");
            return;
        }

        Expression.Write(output);
        output.Write((IsSelf ? ":" : ".") + Name);
    }

    public override string[] GetNames() => [.. Expression.GetNames(), Name];
}
