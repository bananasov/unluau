// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Lifter.Expressions;

public class BooleanLiteral(bool value) : Expression, IComparable<bool>
{
    public bool Value { get; protected set; } = value;

    public int CompareTo(bool other)
    {
        return Value.CompareTo(other);
    }

    public override void Write(Output output)
    {
        output.Write(Value ? "true" : "false");
    }
}
