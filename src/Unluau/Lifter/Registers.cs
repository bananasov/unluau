// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Unluau.Deserializer.Models;
using Unluau.Lifter.Expressions;
using Unluau.Lifter.Statements;
using static Unluau.Lifter.Declaration;

namespace Unluau.Lifter;

public sealed class Registers
{
    public int Count { get; }
    public int Top { get; private set; }
    public bool ReassignOccupiedRegisters { get; set; } = false;

    private readonly IDictionary<int, Declaration> declerations;
    private readonly IDictionary<int, Expression> expressions;
    private readonly Namer namer;
    private readonly DecompilerOptions options;

    public Registers(Function function, IDictionary<int, Declaration> declerations, IDictionary<int, Expression> expressions, DecompilerOptions options)
    {
        Count = function.MaxStackSize;

        this.declerations = declerations;
        this.expressions = expressions;
        this.options = options;

        namer = new Namer(this);
    }

    public Registers(Function function, DecompilerOptions options)
        : this(function, new Dictionary<int, Declaration>(), new Dictionary<int, Expression>(), options)
    { }

    public Registers(Registers registers)
    {
        Count = registers.Count;

        declerations = new Dictionary<int, Declaration>(registers.declerations);
        expressions = new Dictionary<int, Expression>(registers.expressions);
        options = registers.options;

        namer = new Namer(this);
    }

    public void LoadRegister(int register, Expression expression, Block block, int pc, DeclarationType type = DeclarationType.Local)
    {
        LocalExpression local = LoadTempRegister(register, expression, block, type);

        block.AddStatement(new LocalAssignment(local), pc);
    }

    // Literally just loads a register but doesn't create a local assignment for it. Mainly used for GETVARARGS
    public LocalExpression LoadTempRegister(int register, Expression expression, Block block, Declaration.DeclarationType type)
    {
        Declaration decleration = namer.CreateDecleration(register, expression, block, type, !options.VariableNameGuessing);

        LocalExpression local = new(expression, decleration);

        SetDecleration(register, decleration);
        SetExpression(register, local);

        Top = register;

        return local;
    }

    public void FreeRegisters(Block block)
    {
        int localsCount = 0;
        int upvaluesCount = 0;
        int closuresCount = 0;

        // Eliminate all dead local assignments
        // TODO: Fix this horrendous code
        for (int i = 0; i < block.Statements.Count; i++)
        {
            if (block.Statements[i] is not LocalAssignment assignment)
                continue;

            if (assignment.TryGetVariable(out LocalExpression variable))
            {
                if (variable.Decleration.Referenced == 1)
                {
                    block.Statements.RemoveAt(i);
                    i--;
                }
                else if (declerations.ContainsKey(variable.Decleration.Register))
                {
                    // Update the ID of the variable
                    switch (variable.Decleration.Type)
                    {
                        case DeclarationType.Local:
                            declerations[variable.Decleration.Register].Id = localsCount++;
                            break;
                        case DeclarationType.Upvalue:
                            declerations[variable.Decleration.Register].Id = upvaluesCount++;
                            break;
                        case DeclarationType.Closure:
                            declerations[variable.Decleration.Register].Id = closuresCount++;
                            break;
                    }
                }
            }
            else if (assignment.TryGetVariables(out ExpressionList expressionList))
            {
                foreach (Expression? expression in expressionList.Expressions)
                {
                    if (expression is LocalExpression local && declerations.ContainsKey(local.Decleration.Register))
                    {
                        // Update the ID of the variable
                        switch (local.Decleration.Type)
                        {
                            case DeclarationType.Local:
                                declerations[local.Decleration.Register].Id = localsCount++;
                                break;
                            case DeclarationType.Upvalue:
                                declerations[local.Decleration.Register].Id = upvaluesCount++;
                                break;
                            case DeclarationType.Closure:
                                declerations[local.Decleration.Register].Id = closuresCount++;
                                break;
                        }
                    }
                }
            }
        }

        namer.PurifyVariableNames();

        declerations.Clear();
        expressions.Clear();
    }

    public void FreeRegister(int register, Block block)
    {
        if (GetDecleration(register, false) is not null)
        {
            // Remove decleration and expression
            declerations.Remove(register);
            expressions.Remove(register);
        }
    }

    public void MoveRegister(int fromRegister, int toRegister)
    {
        Declaration decleration = GetDecleration(fromRegister)!;

        SetDecleration(toRegister, decleration);
        SetExpression(toRegister, expressions[fromRegister]);
    }

    public IList<Declaration> GetDeclerations() => declerations.Values.ToList();

    public IDictionary<int, Declaration> GetDeclerationDict() => declerations;

    public Declaration? GetDecleration(int register, bool reference = true)
    {
        if (!declerations.TryGetValue(register, out Declaration? decleration))
            return null;

        if (reference)
            decleration.Referenced++;

        SetDecleration(register, decleration);

        return decleration;
    }

    public bool IsEmpty(int register) => !(declerations.ContainsKey(register) && expressions.ContainsKey(register));

    public void SetDecleration(int register, Declaration decleration)
    {
        declerations.Remove(register);
        declerations.Add(register, decleration);
    }

    public Expression? GetExpression(int register, bool reference = true)
    {
        Declaration? decleration = GetDecleration(register, reference);

        if (!expressions.TryGetValue(register, out Expression? expression))
            return null;

        if (decleration is not null)
            ((LocalExpression)expression).Decleration = decleration;

        return expression;
    }

    public Expression GetExpressionValue(int register)
        => ((LocalExpression)GetExpression(register, false)!).Expression;

    public Expression GetRefExpressionValue(int register)
        => ((LocalExpression)GetExpression(register)!).Expression;

    public void SetExpression(int register, Expression expression)
        => expressions[register] = expression;
}
