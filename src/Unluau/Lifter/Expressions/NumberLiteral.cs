// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Lifter.Expressions;

public sealed class NumberLiteral(double value) : Expression, IComparable<double>
{
    public double Value { get; } = value;

    public override void Write(Output output) => output.Write(Value.ToString());

    public int CompareTo(double other) => Value.CompareTo(other);
}
