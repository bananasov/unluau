// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Unluau.Lifter.Statements;

namespace Unluau.Lifter.Expressions;

public class Closure(IList<Decleration> arguments, bool hasVararg, Block block, int fId) : Expression
{
    public IList<Decleration> Arguments { get; protected set; } = arguments;
    public bool HasVararg { get; protected set; } = hasVararg;
    public Block Block { get; protected set; } = block;
    public int FunctionId { get; protected set; } = fId;

    public override void Write(Output output)
    {
        output.Write("(");

        bool first = true;
        foreach (Decleration argument in Arguments)
        {
            if (!first)
                output.Write(", ");
            else
                first = false;

            output.Write(argument.Name);
        }

        if (HasVararg)
            output.Write($"{(Arguments.Count > 0 ? ", " : "")}...");

        output.WriteLine(")");

        // Add null check for Block
        if (Block != null)
            Block.Write(output);
        else
            output.WriteLine("-- [Unluau: Missing function body]");

        output.Write("end");
    }
}
