// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using System.Numerics;
using Serilog;
using Unluau.Deserializer.Models;
using Unluau.Lifter.Expressions;
using Unluau.Lifter.Statements;
using Unluau.Utilities;

namespace Unluau.Lifter;

public sealed class BytecodeLifter(Chunk chunk, DecompilerOptions options)
{
    private enum CaptureType : byte
    {
        Value,
        Reference,
        Upvalue
    }

    public OuterBlock LiftProgram()
    {
        Function main = chunk.Functions[chunk.MainIndex];
        Registers registers = CreateRegisters(main);

        var block = new OuterBlock(LiftBlock(main, registers));

        // Note: these values doesn't get cleared after each test in Unluau.Test so we have to do it
        // manually here.
        Declaration.ResetCounters();

        return block;
    }

    private Block LiftBlock(Function function, Registers registers, int pcStart = 0, int pcStop = -1)
    {
        if (pcStop == -1)
            pcStop = function.Instructions.Count;

        Block block = new Block();

        for (int pc = pcStart; pc < pcStop; pc++)
        {
            Instruction instruction = function.Instructions[pc];
            OpProperties properties = instruction.GetProperties();

            switch (properties.Code)
            {
                case OpCode.LOADKX:
                case OpCode.LOADK:
                    {
                        Constant target = properties.Code == OpCode.LOADK
                            ? function.Constants[instruction.D] : function.GetConstant(++pc);

                        registers.LoadRegister(instruction.A, ConstantToExpression(target), block, pc);
                        break;
                    }
                case OpCode.LOADN:
                    {
                        registers.LoadRegister(instruction.A, new NumberLiteral(instruction.D), block, pc);
                        break;
                    }
                case OpCode.GETGLOBAL:
                    {
                        Constant target = function.GetConstant(++pc);

                        registers.LoadRegister(instruction.A, GetConstantAsGlobal(target), block, pc);
                        break;
                    }
                case OpCode.SETGLOBAL:
                    {
                        Constant target = function.GetConstant(++pc);

                        block.AddStatement(new Assignment(GetConstantAsGlobal(target), registers.GetExpression(instruction.A)!), pc);
                        break;
                    }
                case OpCode.GETIMPORT:
                    {
                        ImportConstant target = (ImportConstant)function.Constants[instruction.D];

                        if (target.Value.Count > 1)
                        {
                            Expressions.Expression expression = new NameIndex(new Global(target.Value[0].Value), target.Value[1].Value);

                            if (target.Value.Count > 2)
                                expression = new NameIndex(expression, target.Value[2].Value);

                            registers.LoadRegister(instruction.A, expression, block, pc);
                        }
                        else
                            registers.LoadRegister(instruction.A, GetConstantAsGlobal(target), block, pc);

                        // Skip next instruction (we used the constant instead of AUX)
                        pc++;
                        break;
                    }
                case OpCode.NAMECALL:
                case OpCode.GETTABLEKS:
                    {
                        Constant target = function.GetConstant(++pc);
                        string targetValue = (target as StringConstant)!.Value;

                        bool isNamecall = properties.Code == OpCode.NAMECALL;
                        Expression nameExpression = registers.GetExpression(instruction.B)!;

                        Expression expression = new NameIndex(nameExpression, targetValue, isNamecall);

                        // This is a namecall and the function name is format we need to account for string interpolation
                        if (isNamecall && targetValue == "format")
                        {
                            // Extract the name index from the expression
                            NameIndex? nameIndex = expression as NameIndex;

                            if (options.PerferStringInterpolation)
                            {
                                // Safely extract the format string
                                var localExpr = nameIndex?.Expression as LocalExpression;
                                if (localExpr?.Expression is StringLiteral stringLiteral)
                                {
                                    string format = stringLiteral.Value;
                                    expression = new InterpolatedStringLiteral(format, []);
                                }
                            }
                            else
                            {
                                // Otherwise add an expression group around the string literal
                                if (nameIndex != null)
                                {
                                    nameIndex.Expression = new ExpressionGroup(nameIndex.Expression);
                                    expression = nameIndex;
                                }
                            }
                        }

                        registers.LoadRegister(instruction.A, expression, block, pc);
                        break;
                    }
                case OpCode.GETTABLEN:
                    {
                        ExpressionIndex index = new ExpressionIndex(registers.GetExpression(instruction.B)!, new NumberLiteral(instruction.C + 1));

                        registers.LoadRegister(instruction.A, index, block, pc);
                        break;
                    }
                case OpCode.GETTABLE:
                    {
                        ExpressionIndex expressionIndex = new ExpressionIndex(registers.GetExpression(instruction.B)!, registers.GetExpression(instruction.C)!);

                        registers.LoadRegister(instruction.A, expressionIndex, block, pc);
                        break;
                    }
                case OpCode.FASTCALL:
                case OpCode.CALLFB:
                case OpCode.CALL:
                    {
                        Builtin? builtin = null;

                        if (properties.Code == OpCode.FASTCALL)
                        {
                            builtin = Builtin.FromId(instruction.A);

                            instruction = function.Instructions[pc += instruction.C + 1];
                        }

                        IList<Expression> arguments = [];

                        Expression callFunction = builtin is null ? registers.GetExpression(instruction.A)! : builtin!.Expression;

                        int numArgs = instruction.B > 0 ? instruction.B : (registers.Top - instruction.A) + 1;

                        for (int slot = 1 + IsSelf(callFunction); slot < numArgs; ++slot)
                        {
                            int register = instruction.A + slot;
                            Expression? expression = registers.GetExpression(register);

                            if (expression is not null)
                            {
                                arguments.Add(expression);

                                registers.FreeRegister(register, block);
                            }
                        }

                        // Free the function register if we used it
                        if (builtin is null)
                            registers.FreeRegister(instruction.A, block);

                        Expression call = new FunctionCall(callFunction, arguments);

                        // Note: we do this for string interpolation to work
                        var callFunctionValue = callFunction.GetValue();
                        if (callFunctionValue is InterpolatedStringLiteral literal)
                        {
                            literal.Arguments = arguments;
                            call = literal;
                        }

                        if (instruction.C - 1 == 0)
                            block.AddStatement(call, pc);
                        else
                            registers.LoadRegister(instruction.A, call, block, pc);

                        // The call consumes its arguments so the stack top is now the result register.
                        registers.SetTop(instruction.A);

                        // CALLFB carries a feedback slot in its AUX word.
                        if (properties.Code == OpCode.CALLFB)
                            pc++;
                        break;
                    }
                case OpCode.MOVE:
                    {
                        //Console.WriteLine($"{pc}, {function.DebugName}");
                        Expression fromExpression = registers.GetExpression(instruction.B)!;

                        // If our target register is empty, then load into that register
                        if (registers.IsEmpty(instruction.A))
                            registers.LoadRegister(instruction.A, fromExpression, block, pc);
                        else
                        {
                            // Now create the reassignment
                            block.AddStatement(new Assignment(registers.GetExpression(instruction.A)!, fromExpression), pc);
                        }
                        break;
                    }
                case OpCode.LOADNIL:
                    {
                        registers.LoadRegister(instruction.A, new NilLiteral(), block, pc);
                        break;
                    }
                case OpCode.LOADB:
                    {
                        registers.LoadRegister(instruction.A, new BooleanLiteral(instruction.B == 1), block, pc);
                        break;
                    }

                // Uses register for right hand expression
                case OpCode.ADD:
                case OpCode.SUB:
                case OpCode.MUL:
                case OpCode.DIV:
                case OpCode.MOD:
                case OpCode.POW:
                case OpCode.AND:
                case OpCode.OR:
                // Uses constant for right hand expression
                case OpCode.ADDK:
                case OpCode.SUBK:
                case OpCode.MULK:
                case OpCode.DIVK:
                case OpCode.MODK:
                case OpCode.POWK:
                case OpCode.ANDK:
                case OpCode.ORK:
                    {
                        //Console.WriteLine($"{properties.Code >= OpCode.ADDK}   {properties.Code}");
                        Expression right = (properties.Code >= OpCode.ADDK) ? ConstantToExpression(function.Constants[instruction.C])
                            : registers.GetExpression(instruction.C)!;
                        Expression left = registers.GetExpression(instruction.B)!;

                        // Get the equivalent binary operation for the opcode
                        BinaryExpression.BinaryOperation operation = BinaryExpression.GetBinaryOperation(properties.Code);

                        // Get the prescedence of the left and right hand expressions and the current operation
                        int leftPresedence = BinaryExpression.GetBinaryOperationPrescedence(left), rightPrescedence = BinaryExpression.GetBinaryOperationPrescedence(right);
                        int currentPrescedence = BinaryExpression.GetBinaryOperationPrescedence(operation);

                        // If the left hand expression has a lower prescedence than the current operation, we need to wrap it in an expression group
                        if (leftPresedence < currentPrescedence && leftPresedence > 0)
                            left = new ExpressionGroup(left);

                        // If the right hand expression has a lower prescedence than the current operation, we need to wrap it in an expression group
                        if (rightPrescedence < currentPrescedence && rightPrescedence > 0)
                            right = new ExpressionGroup(right);

                        BinaryExpression binary = new BinaryExpression(left, operation, right);

                        registers.LoadRegister(instruction.A, binary, block, pc);
                        break;
                    }
                case OpCode.CONCAT:
                    {
                        // Kinda annoying, gotta unravel the whole TING
                        Expression expression = BuildConcat(registers, instruction.B, instruction.C);

                        registers.LoadRegister(instruction.A, expression, block, pc);
                        break;
                    }
                case OpCode.NOT:
                case OpCode.LENGTH:
                case OpCode.MINUS:
                    {
                        registers.LoadRegister(instruction.A, registers.GetExpression(instruction.B)!, block, pc);
                        break;
                    }
                case OpCode.SETTABLEKS:
                    {
                        StringConstant target = (StringConstant)function.GetConstant(++pc);
                        Expression? table = registers.GetExpression(instruction.B);
                        if (table is not LocalExpression)
                        {
                            // Skip this instruction if table is null or not a LocalExpression
                            break;
                        }
                        Expression tableValue = ((LocalExpression)table).Expression;

                        if (options.InlineTableDefintions && tableValue is TableLiteral literal)
                        {
                            if (((LocalExpression)table).Decleration.Referenced == 1)
                                tableValue = registers.GetRefExpressionValue(instruction.B);

                            TableLiteral tableLiteral = literal;

                            if (tableLiteral.MaxEntries > tableLiteral.Entries.Count)
                            {
                                tableLiteral.AddEntry(new TableLiteral.Entry(GetConstantAsGlobal(target), registers.GetExpression(instruction.A)!));
                                break;
                            }
                        }

                        NameIndex nameIndex = new NameIndex(table, target.Value);

                        block.AddStatement(new Assignment(nameIndex, registers.GetExpression(instruction.A)!), pc);
                        break;
                    }
                case OpCode.SETTABLE:
                    {
                        Expression expression = registers.GetRefExpressionValue(instruction.C), value = registers.GetExpression(instruction.A)!;
                        Expression? table = registers.GetExpression(instruction.B, false);
                        if (table is not LocalExpression)
                        {
                            break;
                        }
                        Expression tableValue = ((LocalExpression)table).Expression;

                        if (options.InlineTableDefintions && tableValue is TableLiteral literal)
                        {
                            TableLiteral tableLiteral = literal;

                            if (tableLiteral.MaxEntries > tableLiteral.Entries.Count)
                            {
                                tableLiteral.AddEntry(new TableLiteral.Entry(expression, value));
                                break;
                            }
                        }

                        if (expression is NumberLiteral || expression is StringLiteral)
                            expression = new ExpressionIndex(table, expression);

                        block.AddStatement(new Assignment(expression, value), pc);
                        break;
                    }
                case OpCode.SETTABLEN:
                    {
                        ExpressionIndex index = new ExpressionIndex(registers.GetExpression(instruction.B)!, new NumberLiteral(instruction.C + 1));
                        Expression value = registers.GetExpression(instruction.A)!;

                        block.AddStatement(new Assignment(index, value), pc);
                        break;
                    }
                case OpCode.NEWTABLE:
                    {
                        // Todo: rewrite this stuff so it all works with 64 bit integers
                        int arraySize = Convert.ToInt32(function.Instructions[++pc].Value);
                        int hashSize = instruction.B == 0 ? 0 : (1 << (instruction.B - 1));

                        TableLiteral expression;

                        if (arraySize > 0)
                            expression = new TableLiteral(arraySize, true);
                        else
                            expression = new TableLiteral(hashSize, false);

                        if (options.InlineTableDefintions && hashSize > 0)
                            expression.MaxEntries = hashSize;

                        registers.LoadRegister(instruction.A, expression, block, pc);
                        break;
                    }
                case OpCode.SETLIST:
                    {
                        TableLiteral tableLiteral = (TableLiteral)registers.GetExpressionValue(instruction.A);

                        for (int slot = 0; slot < instruction.C - 1; slot++)
                            tableLiteral.AddEntry(new TableLiteral.Entry(null, registers.GetRefExpressionValue(slot + instruction.B)));

                        // Skip next instruction because we didn't use AUX
                        pc++;
                        break;
                    }
                case OpCode.DUPTABLE:
                    {
                        Constant constant = function.Constants[instruction.D];

                        TableLiteral tableLiteral;

                        if (constant is TableWithConstantsConstant withConstants)
                        {
                            // v7+: the table's keys and values are fully specified by the constant.
                            tableLiteral = TableWithConstantsToLiteral(withConstants);
                        }
                        else
                        {
                            TableConstant target = (TableConstant)constant;

                            tableLiteral = new TableLiteral(target.Value.Count, false);

                            if (options.InlineTableDefintions)
                                tableLiteral.MaxEntries = target.Value.Count;
                        }

                        registers.LoadRegister(instruction.A, tableLiteral, block, pc);
                        break;
                    }
                case OpCode.GETVARARGS:
                    {
                        int count = instruction.B - 1;

                        if (count > 0)
                        {
                            ExpressionList expressions = new ExpressionList(count);

                            for (int i = 0; i < count; ++i)
                            {
                                int register = instruction.A + i;

                                expressions.Append(registers.LoadTempRegister(register, new Vararg(), block, Declaration.DeclarationType.Local));

                                // All of the variables need to be referenced more than once so that we don't end up
                                // printing '...' for each of their references.
                                registers.GetDeclerationDict()[register].Referenced = 2;
                            }

                            block.AddStatement(new LocalAssignment(expressions, new Vararg()), pc);
                        }
                        else
                            registers.LoadRegister(instruction.A, new Vararg(), block, pc);
                        break;
                    }
                case OpCode.JUMPIF:
                case OpCode.JUMPIFNOT:
                case OpCode.JUMPIFEQ:
                case OpCode.JUMPIFNOTEQ:
                case OpCode.JUMPIFNOTLT:
                case OpCode.JUMPIFLT:
                case OpCode.JUMPIFNOTLE:
                case OpCode.JUMPIFLE:
                case OpCode.JUMPXEQKNIL:
                case OpCode.JUMPXEQKB:
                case OpCode.JUMPXEQKN:
                case OpCode.JUMPXEQKS:
                    {
                        bool auxUsed = false;
                        // Console.WriteLine(instruction.Code.ToString());
                        Expression condition = GetCondition(registers, instruction, function.Instructions[pc + 1], function.Constants, ref auxUsed);

                        // If the next instruction is a JUMPBACK instruction, then we must be dealing with a repeat..until loop.
                        Instruction nextInstruction = function.Instructions[pc + 1];
                        if (nextInstruction.GetProperties().Code == OpCode.JUMPBACK)
                        {
                            // We need to invert the condition, because repeat..until loops are reversed.
                            condition = InvertCondition(condition);

                            Block body = new();

                            // Now we need to take all of the statements created after the inital program counter, and add them to our block.
                            for (int i = pc + nextInstruction.D; i < pc + 1; ++i)
                            {
                                if (block.PcMap.TryGetValue(i, out var stmt))
                                {
                                    block.Statements.Remove(stmt);
                                    block.PcMap.Remove(i);

                                    body.AddStatement(stmt, i);
                                }
                            }

                            registers.FreeRegisters(body);

                            block.AddStatement(new RepeatUntil(condition, body), pc);
                            break;
                        }

                        Registers newRegisters = new Registers(registers);
                        Statement statement = new IfElse(condition, LiftBlock(function, newRegisters, auxUsed ? pc + 2 : pc + 1, (pc += instruction.D) + 1));

                        nextInstruction = function.Instructions[pc];
                        switch (nextInstruction.GetProperties().Code)
                        {
                            case OpCode.JUMP:
                                {
                                    IfElse ifElse = (IfElse)statement;

                                    newRegisters = new Registers(registers);
                                    ifElse.ElseBody = LiftBlock(function, newRegisters, pc + 1, (pc += nextInstruction.D) + 1);

                                    // Little optimization to include elseifs
                                    if (ifElse.ElseBody is Block { Statements: [IfElse elseIf] })
                                        ifElse.ElseBody = elseIf;
                                    break;
                                }
                            case OpCode.JUMPBACK:
                                {
                                    IfElse ifElse = (IfElse)statement;

                                    statement = new WhileLoop(ifElse.Condition, ifElse.IfBody);
                                    break;
                                }
                        }

                        // Check if the current instruction is a simple jump instruction
                        if ((properties.Code == OpCode.JUMPIF || properties.Code == OpCode.JUMPIFNOT) && statement is IfElse @else)
                        {
                            // These are the two instructions that are always used for `and` and `or` statements.
                            // We need to check if the register that the unary operator references is the same as
                            // the one being reassigned in the body of the if statement.
                            byte register = instruction.A;
                            IfElse ifElse = @else;

                            // If our condition is a unary expression and the body of the if statement is a local assignment
                            // we can go on to check if the unary expression is referencing the same register as the local assignment.
                            if (ifElse.IfBody.Statements.Count == 1
                                && ifElse.IfBody.Statements.First() is LocalAssignment localAssignment)
                            {
                                LocalExpression? expression = localAssignment.Expression as LocalExpression;
                                UnaryExpression? unaryCondition = ifElse.Condition as UnaryExpression;

                                if (expression!.Decleration.Register == register)
                                {
                                    // We know that the current jump instruction represents an `and` or `or` statement.
                                    Expression left = unaryCondition is null ? ifElse.Condition : unaryCondition!.Expression;
                                    Expression right = expression!.Expression;

                                    var operation = unaryCondition is null ? BinaryExpression.BinaryOperation.And : BinaryExpression.BinaryOperation.Or;

                                    registers.LoadRegister(register, new BinaryExpression(left, operation, right), block, pc);
                                    break;
                                }
                            }
                        }

                        block.AddStatement(statement, pc);
                        break;
                    }
                case OpCode.NEWCLOSURE:
                case OpCode.DUPCLOSURE:
                    {
                        int functionId = properties.Code == OpCode.DUPCLOSURE ? ((ClosureConstant)function.Constants[instruction.D]).Value : instruction.D;

                        Function newFunction = properties.Code == OpCode.DUPCLOSURE ? function.GlobalFunctions[functionId] : function.GetFunction(functionId);
                        Registers newRegisters = CreateRegisters(newFunction);

                        while (newFunction.Upvalues.Count < newFunction.MaxUpvalues)
                        {
                            Instruction capture = function.Instructions[++pc];
                            var captureProperties = capture.GetProperties();
                            var captureType = (CaptureType)capture.A;

                            if (captureProperties.Code != OpCode.CAPTURE)
                                throw new DecompilerException(Stage.Lifter, $"Expected capture instruction following NEWCLOSURE/DUPCLOSURE (fId: {function.Id}, code: {captureProperties.Code}, pc: {pc})");

                            LocalExpression? expression;

                            switch (captureType)
                            {
                                case CaptureType.Reference:
                                    // We can only have reference capture types when creating a new closure.
                                    if (properties.Code == OpCode.DUPCLOSURE)
                                        throw new DecompilerException(Stage.Lifter, $"Invalid reference capture type when duplicating closure");

                                    goto case CaptureType.Value;
                                case CaptureType.Value:
                                    var type = options.RenameUpvalues ? Declaration.DeclarationType.Upvalue : Declaration.DeclarationType.Local;

                                    expression = (LocalExpression)registers.GetExpression(capture.B)!;
                                    expression.Decleration.Type = type;
                                    break;
                                case CaptureType.Upvalue:
                                    // We've got an existing upvalue
                                    expression = function.Upvalues[capture.B];
                                    break;
                                default:
                                    throw new DecompilerException(Stage.Lifter, $"Unknown capture type {capture.A}");
                            }

                            expression!.Decleration.Referenced++;

                            // Add the upvalue to our new function
                            newFunction.Upvalues.Add(expression);
                        }

                        registers.LoadRegister(instruction.A, new Closure(newRegisters.GetDeclerations(), newFunction.IsVararg, LiftBlock(newFunction, newRegisters), functionId), block, pc);
                        break;
                    }
                case OpCode.GETUPVAL:
                    {
                        LocalExpression expression = function.Upvalues[instruction.B];

                        registers.LoadRegister(instruction.A, expression, block, pc, expression.Decleration.Type);
                        break;
                    }
                case OpCode.SETUPVAL:
                    {
                        LocalExpression upvalue = function.Upvalues[instruction.B];

                        block.AddStatement(new Assignment(upvalue, registers.GetExpression(instruction.A)!), pc);
                        break;
                    }
                case OpCode.CLOSEUPVALS:
                    // VM bookkeeping only; nothing to lift.
                    break;
                case OpCode.RETURN:
                    {
                        IList<Expression> expressions = [];

                        int numArgs = instruction.B > 0 ? instruction.B - 1 : registers.Top - instruction.A + 1;

                        for (int slot = 0; slot < numArgs; ++slot)
                            expressions.Add(registers.GetExpression(instruction.A + slot)!);

                        if (pc + 1 < function.Instructions.Count || expressions.Count > 0)
                            block.AddStatement(new Return(expressions), pc);
                        break;
                    }
                case OpCode.FORNPREP:
                    {
                        Expression limit = registers.GetExpression(instruction.A)!;
                        Expression step = registers.GetExpression(instruction.A + 1)!;

                        LocalExpression index = (LocalExpression)registers.GetExpression(instruction.A + 2)!;

                        foreach (var statement in block.Statements)
                        {
                            if (statement is LocalAssignment localAssignment && localAssignment.Expression is LocalExpression localExpression && localExpression.Decleration.Id == index.Decleration.Id)
                            {
                                block.Statements.Remove(statement);
                                break;
                            }
                        }

                        Assignment assignment = new(new Global(index.Decleration.Name), index.GetValue()!);
                        Block body = LiftBlock(function, registers, pc + 1, pc += instruction.D);

                        block.AddStatement(new ForLoopNumeric(assignment, limit, step, body), pc);
                        break;
                    }
                case OpCode.FORGPREP:
                case OpCode.FORGPREP_INEXT:
                case OpCode.FORGPREP_NEXT:
                    {
                        List<Declaration> variables = [];
                        ExpressionList values = new(3);

                        // Fill expressions. We are assuming the following register format: generator, state, index
                        for (int register = instruction.A; register < 3; ++register)
                        {
                            Expression? expression = registers.GetExpression(register);

                            if (expression is not null && expression.GetValue() is NilLiteral)
                                values.Append(null);
                            else
                                values.Append(expression);
                        }

                        var loopInstruction = function.Instructions[pc + instruction.D + 1];

                        // Make sure we have a FORGLOOP instruction following.
                        if (loopInstruction.Code != OpCode.FORGLOOP)
                            throw new DecompilerException(Stage.Lifter, "Expected FORGLOOP following for loop body");

                        var varCount = instruction.Code == OpCode.FORGPREP_INEXT ? 2 : function.Instructions[pc + instruction.D + 2].Value;

                        // Load all of the variables with placeholder values at at the third register. The first two are
                        // reserved for the VM.
                        for (int count = 1; count <= varCount; count++)
                        {
                            int register = count + 2 + instruction.A;

                            registers.LoadTempRegister(register, new NilLiteral(), block, Declaration.DeclarationType.Local);
                            variables.Add(registers.GetDecleration(register)!);
                        }

                        // Lift the loop body into a block
                        Block body = LiftBlock(function, registers, pc + 1, (pc += instruction.D) + 1);

                        block.AddStatement(new ForLoopGeneric(variables, values, body), pc);

                        // Note: Add this so skip the FORGLOOP instruction so that we don't have any warnings come out.
                        pc += 2;
                        break;
                    }

                // Fastcall optimizations. The following setup + CALL instructions lift the actual call.
                case OpCode.FASTCALL1:
                case OpCode.FASTCALL2:
                case OpCode.FASTCALL2K:
                case OpCode.FASTCALL3:
                case OpCode.FASTPCALL:
                    if (properties.HasAux)
                        pc++;
                    break;

                // Instructions that require no code. We have them here so that there are no compiler warnings.
                case OpCode.PREPVARARGS: break;

                default:
                    {
                        Log.Warning($"Encountered unhandled code {properties.Code}, skipping");

                        // If we don't handle the instruction and it has an auxiliary value, we need to skip it
                        if (properties.HasAux)
                            pc++;

                        break;
                    }
            }
        }

        registers.FreeRegisters(block);

        return block;
    }

    private static int IsSelf(Expression expression)
        => expression.GetValue() is NameIndex { IsSelf: true } ? 1 : 0;

    private static BinaryExpression BuildConcat(Registers registers, int from, int to)
    {
        Expression left = registers.GetExpression(from)!;
        Expression right = (from + 1) == to ? registers.GetExpression(to)! : BuildConcat(registers, from + 1, to);

        return new BinaryExpression(left, BinaryExpression.BinaryOperation.Concat, right);
    }

    private static Expression GetCondition(Registers registers, Instruction instruction, Instruction aux, IList<Constant> constants, ref bool auxUsed)
    {
        auxUsed = false;

        OpCode code = instruction.GetProperties().Code;

        if (code == OpCode.JUMPIF || code == OpCode.JUMPIFNOT)
            return code == OpCode.JUMPIFNOT ? registers.GetExpression(instruction.A)!
                        : new UnaryExpression(registers.GetExpression(instruction.A)!, UnaryExpression.UnaryOperation.Not);

        auxUsed = true;

        BinaryExpression.BinaryOperation operation = BinaryExpression.GetBinaryOperation(code);

        if (operation == BinaryExpression.BinaryOperation.CompareGt || operation == BinaryExpression.BinaryOperation.CompareGe)
            return new BinaryExpression(registers.GetExpression((int)aux.Value)!, operation, registers.GetExpression(instruction.A)!);

        Expression? right;
        if (operation == BinaryExpression.BinaryOperation.CompareEq && code != OpCode.JUMPIFEQ)
        {
            if (aux.Value < constants.Count)
            {
                right = code switch
                {
                    // Both instructions contain a constant index as the aux instruction.
                    OpCode.JUMPXEQKN or OpCode.JUMPXEQKS => ConstantToExpression(constants[(int)aux.Value & 0xffffff]),
                    OpCode.JUMPXEQKNIL => new NilLiteral(),
                    _ => ConstantToExpression(constants[(int)aux.Value]),
                };
            }
            else
            {
                right = new NilLiteral(); // really bad fix
            }
        }
        else
            right = registers.GetExpression((int)aux.Value);

        return new BinaryExpression(registers.GetExpression(instruction.A)!, operation, right!);
    }

    private static Expression InvertCondition(Expression expression)
    {
        if (expression is UnaryExpression unary)
            return unary.Operation is UnaryExpression.UnaryOperation.Not ? unary.Expression : expression;

        return new UnaryExpression(expression, UnaryExpression.UnaryOperation.Not);
    }

    private Registers CreateRegisters(Function function)
    {
        var declerations = LoadDeclerations(function);
        var expressions = LoadExpressions(declerations);

        return new Registers(function, declerations, expressions, options);
    }

    private static Dictionary<int, Declaration> LoadDeclerations(Function function)
    {
        var declerations = new Dictionary<int, Declaration>();

        if (function.DebugInfo != null)
        {
            // Load the entire debug info into the declerations
            foreach (LocalVariable variable in function.DebugInfo.Locals)
                declerations[variable.Slot] = new Declaration(variable);
        }
        else
        {
            for (int slot = 0; slot < function.Parameters; slot++)
                declerations[slot] = new Declaration(slot, "arg" + (slot + 1), 0);
        }

        return declerations;
    }

    private static Dictionary<int, Expression> LoadExpressions(Dictionary<int, Declaration> declerations)
    {
        var expressions = new Dictionary<int, Expression>();

        foreach (KeyValuePair<int, Declaration> decleration in declerations)
            expressions[decleration.Key] = new LocalExpression(null!, decleration.Value);

        return expressions;
    }

    private static Expression ConstantToExpression(Constant constant) => constant switch
    {
        StringConstant stringConstant => new StringLiteral(stringConstant.Value),
        NumberConstant numberConstant => new NumberLiteral(numberConstant.Value),
        BoolConstant boolConstant => new BooleanLiteral(boolConstant.Value),
        NilConstant => new NilLiteral(),
        ImportConstant importConstant => ImportToGlobal(importConstant),
        VectorConstant vectorConstant => new VectorLiteral(vectorConstant.Value),
        VectorDConstant vectorDConstant => new VectorLiteral(new Vector4(
            (float)vectorDConstant.Value.X,
            (float)vectorDConstant.Value.Y,
            (float)vectorDConstant.Value.Z,
            (float)vectorDConstant.Value.W)),
        TableWithConstantsConstant tableWithConstants => TableWithConstantsToLiteral(tableWithConstants),
        _ => throw new DecompilerException(Stage.Lifter, "unexpected constant passed to 'ConstantToExpression'"),
    };

    private static TableLiteral TableWithConstantsToLiteral(TableWithConstantsConstant constant)
    {
        TableLiteral literal = new(constant.Value.Count, false);

        foreach (TableConstantEntry entry in constant.Value)
        {
            Expression key = ConstantToExpression(entry.Key);
            Expression value = entry.Value is null ? new NumberLiteral(0) : ConstantToExpression(entry.Value);

            literal.AddEntry(new TableLiteral.Entry(key, value));
        }

        return literal;
    }

    private static Global ImportToGlobal(ImportConstant import)
    {
        IList<string> names = [with(import.Value.Count)];

        foreach (StringConstant stringConstant in import.Value)
            names.Add(stringConstant.Value);

        return new Global(names);
    }

    private static Expression GetConstantAsGlobal(Constant constant)
    {
        Expression expression = ConstantToExpression(constant);

        if (expression is StringLiteral stringLiteral)
            return new Global(stringLiteral.Value);

        if (constant.Type != ConstantType.Import)
            throw new DecompilerException(Stage.Lifter, $"unable to get Import from constant of type \"{constant.Type}\"");

        return expression;
    }
}
