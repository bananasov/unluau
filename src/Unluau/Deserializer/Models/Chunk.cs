// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using System.Text;

namespace Unluau.Deserializer.Models;

public sealed class Chunk
{
    public IList<Function> Functions { get; set; } = [];
    public int MainIndex { get; set; }

    public override string ToString()
    {
        StringBuilder builder = new();

        foreach (Function function in Functions)
            builder.Append(function).Append('\n');

        builder.Append("Main Function: ").Append(MainIndex);
        return builder.ToString();
    }
}
