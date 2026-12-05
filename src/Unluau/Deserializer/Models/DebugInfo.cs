// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Deserializer.Models;

public class LocalVariable
{
    public required string Name { get; set; }
    public int StartPc { get; set; }
    public int EndPc { get; set; }
    public byte Slot { get; set; }
}

public class DebugInfo
{
    public IList<LocalVariable> Locals { get; set; }
    public IList<string> Upvalues { get; set; }

    public override string ToString()
    {
        return "DebugInfo enabled.";
    }
}
