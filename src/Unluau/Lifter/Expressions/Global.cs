// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Lifter.Expressions;

public sealed class Global : Expression, IComparable<string>
{
    public string Value { get; }

    public Global(string value)
        => Value = value;

    public Global(IList<string> value)
        => Value = string.Join(".", value);

    public override void Write(Output output)
        => output.Write(Value);

    public int CompareTo(string? other) => Value.CompareTo(other);

    public override string[] GetNames() => [Value];
}
