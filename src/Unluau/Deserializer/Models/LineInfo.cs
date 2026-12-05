// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Deserializer.Models;

public sealed class LineInfo
{
    public byte LineGapLog { get; init; }
    public IList<byte> LineInfoList { get; set; } = [];
    public IList<int> AbsLineInfoList { get; set; } = [];
}
