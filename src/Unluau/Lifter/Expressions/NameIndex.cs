// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Lifter.Expressions;

public class NameIndex(Expression expression, string name, bool isSelf = false) : Expression
{
    public Expression Expression { get; set; } = expression;
    public string Name { get; set; } = name;
    public bool IsSelf { get; set; } = isSelf;

    public override void Write(Output output)
    {
        // Add null check
        if (Expression == null)
        {
            output.Write("nil");
            return;
        }

        Expression.Write(output);
        output.Write((IsSelf ? ":" : ".") + Name);
    }

    public override string[] GetNames()
    {
        string[] names = Expression.GetNames();

        if (names is null)
        {
            return new string[] { Name };
        }

        return names.Append(Name).ToArray();
    }
}
