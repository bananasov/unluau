// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using System.Text;

namespace Unluau.Deserializer.Models;

public class Chunk
{
    public IList<Function> Functions { get; set; }
    public int MainIndex { get; set; }

    public override string ToString()
    {
        StringBuilder builder = new StringBuilder();

        foreach(Function function in Functions)
        {
            builder.Append(function.ToString() + "\n");
        }

        builder.Append("Main Function: " + MainIndex);
        return builder.ToString();
    }
}
