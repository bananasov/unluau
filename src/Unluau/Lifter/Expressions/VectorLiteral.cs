// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using System.Numerics;

namespace Unluau.Lifter.Expressions;

public sealed class VectorLiteral(Vector4 vec) : Expression
{
    public Vector4 Vec { get; } = vec;

    public override void Write(Output output)
    {
        // Vector3 seems to be the only builtin type used for vector constant, yet vector constant holds 4 floats.
        output.Write($"Vector3.new({Vec.X}, {Vec.Y}, {Vec.Z})");
    }
}
