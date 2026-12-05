// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Lifter.Expressions;

public sealed class BooleanLiteral(bool value) : Expression, IComparable<bool>, IEquatable<BooleanLiteral>
{
    public bool Value { get; } = value;

    public int CompareTo(bool other) => Value.CompareTo(other);

    public bool Equals(BooleanLiteral? other) => other is not null && Value == other.Value;

    public override bool Equals(object? obj) => Equals(obj as BooleanLiteral);

    public override int GetHashCode() => Value.GetHashCode();

    public override void Write(Output output) => output.Write(Value ? "true" : "false");
}
