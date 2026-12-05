// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Lifter;

public sealed class Output(TextWriter writer)
{
    private int position = 0;

    public int IndentationLevel { get; set; }

    public int Position => position;

    public bool SpaceChildren { get; set; }

    public Output()
        : this(Console.Out)
    { }

    public void Indent() => IndentationLevel += 3;

    public void Unindent() => IndentationLevel -= 3;

    public void Write(string value)
    {
        MoveCursor();

        writer.Write(value);
        position += value.Length;
    }

    public void WriteLine(string value)
    {
        MoveCursor();

        writer.Write(value + '\n');
        position = 0;
    }

    public void WriteLine() => WriteLine(string.Empty);

    private void MoveCursor()
    {
        if (position != 0)
            return;

        for (int i = 0; i < IndentationLevel; i++)
        {
            writer.Write(' ');
            position++;
        }
    }

    public void Flush() => writer.Flush();
}
