// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Unluau.Lifter.Expressions;
using Unluau.Lifter.Statements;
using static Unluau.Lifter.Declaration;

namespace Unluau.Lifter;

public sealed class NamerOptions
{
    public int NamingDepth { get; set; } = 1;
}

public sealed class Namer(Registers registers)
{
    public Declaration CreateDecleration(int register, Expression expression, Block block, DeclarationType type, bool isRegular = true)
        => isRegular
            ? createRegularDecleration(register, expression, block, type)
            : createNamedDecleration(register, expression, block, type);

    public void PurifyVariableNames()
    {
        foreach (KeyValuePair<int, Declaration> declPair in new Dictionary<int, Declaration>(registers.GetDeclerationDict()))
        {
            string name = declPair.Value.Name;

            if (!name.Contains("_v"))
                continue;

            string realName = name.Split("_v", StringSplitOptions.None)[0];

            registers.SetDecleration(declPair.Key, new Declaration(declPair.Value.Register, updateName(realName), declPair.Value.Location));
        }
    }

    private static Declaration createRegularDecleration(int register, Expression expression, Block block, DeclarationType type)
        => expression is Closure
            ? new Declaration(register, block.Statements.Count, DeclarationType.Closure)
            : new Declaration(register, block.Statements.Count, type);

    private Declaration createNamedDecleration(int register, Expression expression, Block block, DeclarationType type)
    {
        string? name = getName(expression);

        return name is not null
            ? new Declaration(register, updateName(name), block.Statements.Count)
            : createRegularDecleration(register, expression, block, type);
    }

    private static string? getName(Expression expression)
    {
        if (expression is NameIndex nameIndex)
            return nameIndex.Name;

        if (expression is FunctionCall call)
        {
            string[] names = call.GetNames();

            // Note: Roblox uses 'game:GetService' to load modules. We can rename variables that contain
            // these accordingly.
            if (names.Length == 3 && names[0] == "game" && names[1] == "GetService")
                return names[2] + "Service";
        }

        return null;
    }

    private string updateName(string name)
    {
        int count = registers.GetDeclerations().Count(d => d.Name.StartsWith(name + "_v"));
        return name + "_v" + count;
    }
}
