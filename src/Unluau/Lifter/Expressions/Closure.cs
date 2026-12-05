// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Unluau.Lifter.Statements;

namespace Unluau.Lifter.Expressions;

public sealed class Closure(IList<Declaration> arguments, bool hasVararg, Block block, int fId) : Expression
{
    public IList<Declaration> Arguments { get; } = arguments;
    public bool HasVararg { get; } = hasVararg;
    public Block Block { get; } = block;
    public int FunctionId { get; } = fId;

    public override void Write(Output output)
    {
        output.Write("(");
        output.Write(string.Join(", ", Arguments.Select(static argument => argument.Name)));

        if (HasVararg)
            output.Write(Arguments.Count > 0 ? ", ..." : "...");

        output.WriteLine(")");

        if (Block is not null)
            Block.Write(output);
        else
            output.WriteLine("-- [Unluau: Missing function body]");

        output.Write("end");
    }
}
