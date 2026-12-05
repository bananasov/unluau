// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Deserializer.Models;

public enum BytecodeTypes
{
    Nil = 0,
    Boolean,
    Number,
    String,
    Table,
    Function,
    Thread,
    UserData,
    Vector,

    Any = 15,
    OptionalBit = 1 << 7,

    Invalid = 256
};
