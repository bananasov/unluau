// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Lifter.Statements;

public abstract class Statement
{
    public string? Comment { get; set; }

    public abstract void Write(Output output);

    public static void WriteSequence(Output output, IList<Statement> statements)
    {
        for (int i = 0; i < statements.Count; i++)
        {
            Statement statement = statements[i];

            // Add null check for statement
            if (statement is null)
            {
                output.WriteLine("-- [Unluau: null statement]");
                continue;
            }

            if (statement.Comment is not null)
                output.WriteLine("-- " + statement.Comment);

            statement.Write(output);
            output.WriteLine();
        }
    }
}
