// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

namespace Unluau.Lifter.Expressions;

public sealed class TableLiteral(int size, bool isList) : Expression
{
    public sealed class Entry(Expression? key, Expression value)
    {
        public Expression? Key { get; } = key;
        public Expression Value { get; } = value;
    }

    public IList<Entry> Entries { get; } = [with(size)];
    public bool IsList { get; } = isList;
    public bool IsDictionary { get; } = !isList;

    // Used for inlining table definitions
    public int MaxEntries { get; set; }

    public void AddEntry(Entry entry)
        => Entries.Add(entry);

    public override void Write(Output output)
    {
        if (Entries.Count == 0)
        {
            output.Write("{}");
            return;
        }

        output.Write("{ ");

        bool itemsOnNewline = (IsList && Entries.Count > 10) || (IsDictionary && Entries.Count > 5);
        bool isFirst = true;

        if (itemsOnNewline)
            output.Indent();

        foreach (Entry entry in Entries)
        {
            if (!isFirst)
                output.Write(", ");
            else
                isFirst = false;

            if (itemsOnNewline)
                output.WriteLine();

            if (entry.Key is { } key)
            {
                switch (key)
                {
                    case NumberLiteral:
                        output.Write("[");
                        key.Write(output);
                        output.Write("]");
                        break;
                    case StringLiteral stringKey:
                        output.Write(stringKey.Value);
                        break;
                    default:
                        key.Write(output);
                        break;
                }

                output.Write(" = ");
            }

            entry.Value.Write(output);
        }

        if (itemsOnNewline)
        {
            output.Unindent();
            output.WriteLine();
            output.Write("}");
        }
        else
            output.Write(" }");
    }
}
