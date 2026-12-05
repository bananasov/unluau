// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Lifter.Expressions;

public class StringLiteral : Expression, IComparable<string>
{
    public string Value { get; }

    public StringLiteral(string value)
        => Value = Escape(value);

    private static string Escape(string value) => value
        .Replace("\n", "\\n")
        .Replace("\a", "\\a")
        .Replace("\b", "\\b")
        .Replace("\f", "\\f")
        .Replace("\r", "\\r")
        .Replace("\t", "\\t")
        .Replace("\v", "\\v")
        .Replace("\"", "\\\"")
        .Replace("\'", "\\'");

    public override void Write(Output output)
        => output.Write($"\"{Value}\"");

    public int CompareTo(string? other) => Value.CompareTo(other);

    public override string[] GetNames() => [Value];
}
