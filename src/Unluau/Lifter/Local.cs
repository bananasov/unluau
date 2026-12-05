// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Lifter;

public class Local
{
    public string Name { get; protected set; }
    public Local Shadow { get; protected set; }

    public Local(string name, Local shadow = null)
    {
        Name = name;
        Shadow = shadow;
    }
}
