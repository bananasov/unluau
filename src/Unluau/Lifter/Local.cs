// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Lifter;

public class Local(string name, Local shadow)
{
    public string Name { get; protected set; } = name;
    public Local Shadow { get; protected set; } = shadow;
}
