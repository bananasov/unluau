// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Lifter.Expressions;

public abstract class Expression
{
    public abstract void Write(Output output);

    public virtual string[] GetNames() => [];

    public Expression? GetValue() => this switch
    {
        LocalExpression { Expression: var inner } => inner?.GetValue(),
        _ => this
    };
}
