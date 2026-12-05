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

public abstract class Constant
{
    public ConstantType Type { get; protected set; }
    public abstract override string ToString();
}

public class Constant<T> : Constant
{
    public T Value { get; private set; }

    protected Constant(ConstantType type, T value)
    {
        Type = type;
        Value = value;
    }

    public override string ToString() => Value.ToString();
}

public class NilConstant : Constant<object>
{
    public NilConstant()
        : base(ConstantType.Nil, null)
    { }

    public override string ToString()
    {
        return "nil";
    }
}

public class BoolConstant(bool value) : Constant<bool>(ConstantType.Bool, value)
{
    public override string ToString()
    {
        return Value ? "true" : "false";
    }
}

public class NumberConstant(double value) : Constant<double>(ConstantType.Number, value)
{
    public override string ToString()
    {
        return Value.ToString();
    }
}

public class StringConstant(string value) : Constant<string>(ConstantType.String, value)
{
    public override string ToString()
    {
        return $"\"{Value}\"";
    }
}

public class ImportConstant(IList<StringConstant> names) : Constant<IList<StringConstant>>(ConstantType.Import, names)
{
    public override string ToString()
    {
        return $"[{string.Join(",", Value)}]";
    }
}

public class TableConstant(IList<Constant> keys) : Constant<IList<Constant>>(ConstantType.Table, keys)
{
    public override string ToString()
    {
        return $"{{{string.Join(", ", Value)}}}";
    }
}

public class ClosureConstant(int index) : Constant<int>(ConstantType.Closure, index)
{
}

public class VectorConstant(float x, float y, float z, float w) : Constant<Vector4>(ConstantType.Vector, new(x, y, z, w))
{
}
