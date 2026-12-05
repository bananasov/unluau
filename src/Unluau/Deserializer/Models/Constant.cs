// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using System.Numerics;

namespace Unluau.Deserializer.Models;

public enum ConstantType
{
    Nil,
    Bool,
    Number,
    String,
    Import,
    Table,
    Closure,
    Vector
}

public abstract class Constant(ConstantType type)
{
    public ConstantType Type { get; } = type;
    public abstract override string ToString();
}

public abstract class Constant<T>(ConstantType type, T value) : Constant(type)
{
    public T Value { get; } = value;

    public override string ToString() => Value?.ToString() ?? string.Empty;
}

public sealed class NilConstant() : Constant<object>(ConstantType.Nil, null!)
{
    public override string ToString() => "nil";
}

public sealed class BoolConstant(bool value) : Constant<bool>(ConstantType.Bool, value)
{
    public override string ToString() => Value ? "true" : "false";
}

public sealed class NumberConstant(double value) : Constant<double>(ConstantType.Number, value)
{
    public override string ToString() => Value.ToString();
}

public sealed class StringConstant(string value) : Constant<string>(ConstantType.String, value)
{
    public override string ToString() => $"\"{Value}\"";
}

public sealed class ImportConstant(IList<StringConstant> names) : Constant<IList<StringConstant>>(ConstantType.Import, names)
{
    public override string ToString() => $"[{string.Join(",", Value)}]";
}

public sealed class TableConstant(IList<Constant> keys) : Constant<IList<Constant>>(ConstantType.Table, keys)
{
    public override string ToString() => $"{{{string.Join(", ", Value)}}}";
}

public sealed class ClosureConstant(int index) : Constant<int>(ConstantType.Closure, index)
{
}

public sealed class VectorConstant(float x, float y, float z, float w) : Constant<Vector4>(ConstantType.Vector, new(x, y, z, w))
{
}
