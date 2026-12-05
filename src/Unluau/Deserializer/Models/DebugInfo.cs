// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Deserializer.Models;

public sealed class LocalVariable
{
    public required string Name { get; init; }
    public int StartPc { get; init; }
    public int EndPc { get; init; }
    public byte Slot { get; init; }
}

public sealed class DebugInfo
{
    public IList<LocalVariable> Locals { get; set; } = [];
    public IList<string> Upvalues { get; set; } = [];

    public override string ToString() => "DebugInfo enabled.";
}
