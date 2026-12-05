// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Unluau.Utilities;

namespace Unluau.Deserializer.Models;

public sealed class Instruction(uint value, OpCodeEncoding encoding = OpCodeEncoding.None)
{
    public uint Value { get; } = value;

    public OpProperties GetProperties()
        => OpProperties.Map.TryGetValue(Code, out OpProperties? properties)
            ? properties
            : throw new DecompilerException(Stage.Deserializer, $"unhandled operation code ({Code})");

    public byte A
        => (byte)((Value >> 8) & 0xFF);

    public byte B
        => (byte)((Value >> 16) & 0xFF);

    public byte C
        => (byte)((Value >> 24) & 0xFF);

    public int D
        => (int)Value >> 16;

    public int E
        => (int)Value >> 8;

    public OpCode Code
    {
        get
        {
            uint rawCode = Value & 0xFF;

            if (encoding is OpCodeEncoding.Client)
                rawCode *= 203u;

            return (OpCode)rawCode;
        }
    }
}
