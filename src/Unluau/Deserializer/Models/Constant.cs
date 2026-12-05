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
    Vector,
    TableWithConstants,
    IntegerDeprecated,
    ClassShape,
    VectorD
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

public readonly record struct TableConstantEntry(Constant Key, Constant? Value)
{
    public override string ToString() => Value is null ? Key.ToString() : $"{Key} = {Value}";
}

public sealed class TableWithConstantsConstant(IList<TableConstantEntry> entries) : Constant<IList<TableConstantEntry>>(ConstantType.TableWithConstants, entries)
{
    public override string ToString() => $"{{{string.Join(", ", Value)}}}";
}

public readonly record struct ClassShape(
    StringConstant Name,
    byte NumPrivateInstanceProps,
    byte NumPrivateStaticProps,
    IList<StringConstant> PropertyNames,
    IList<StringConstant> MethodNames);

public sealed class ClassShapeConstant(ClassShape shape)
    : Constant<ClassShape>(ConstantType.ClassShape, shape)
{
    public ClassShapeConstant(
        StringConstant name,
        byte numPrivateInstanceProps,
        byte numPrivateStaticProps,
        IList<StringConstant> propertyNames,
        IList<StringConstant> methodNames)
        : this(new ClassShape(
            name,
            numPrivateInstanceProps,
            numPrivateStaticProps,
            propertyNames,
            methodNames))
    {
    }

    public override string ToString() => $"class {Value.Name.Value}";
}

public sealed class VectorDConstant(double x, double y, double z, double w) : Constant<(double X, double Y, double Z, double W)>(ConstantType.VectorD, (x, y, z, w))
{
    public override string ToString() => $"({Value.X}, {Value.Y}, {Value.Z}, {Value.W})";
}
