// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Unluau.Deserializer.Models;
using Unluau.Utilities;

namespace Unluau.Lifter.Expressions;

public class BinaryExpression(Expression left, BinaryExpression.BinaryOperation operation, Expression right) : Expression
{
    public enum BinaryOperation
    {
        Add,
        Subtract,
        Mulitply,
        Divide,
        Modulus,
        Power,
        Concat,
        And,
        Or,
        CompareNe,
        CompareEq,
        CompareGe,
        CompareGt,
        CompareLe,
        CompareLt
    }

    public BinaryOperation Operation { get; set; } = operation;
    public Expression Left { get; set; } = left;
    public Expression Right { get; set; } = right;

    public override void Write(Output output)
    {
        // Add null checks
        if (Left == null || Right == null)
        {
            output.Write("nil");
            return;
        }

        Left.Write(output);
        output.Write($" {BinaryOperationChar(Operation)} ");
        Right.Write(output);
    }

    public static int GetBinaryOperationPrescedence(Expression expression)
    {
        if (expression is LocalExpression local && local.Expression is BinaryExpression binaryExpression)
        {
            return GetBinaryOperationPrescedence(binaryExpression.Operation);
        }
        else
            return 0;
    }

    public static int GetBinaryOperationPrescedence(BinaryOperation operation)
    {
        return operation switch
        {
            BinaryOperation.And or BinaryOperation.Or => 1,
            BinaryOperation.CompareNe or BinaryOperation.CompareEq or BinaryOperation.CompareGe or BinaryOperation.CompareGt or BinaryOperation.CompareLe or BinaryOperation.CompareLt => 2,
            BinaryOperation.Add or BinaryOperation.Subtract => 3,
            BinaryOperation.Mulitply or BinaryOperation.Divide or BinaryOperation.Modulus => 4,
            BinaryOperation.Concat => 5,
            BinaryOperation.Power => 6,
            _ => 0,
        };
    }

    public static string BinaryOperationChar(BinaryOperation operation)
    {
        return operation switch
        {
            BinaryOperation.Add => "+",
            BinaryOperation.Subtract => "-",
            BinaryOperation.Mulitply => "*",
            BinaryOperation.Divide => "/",
            BinaryOperation.Modulus => "%",
            BinaryOperation.Power => "^",
            BinaryOperation.Concat => "...",
            BinaryOperation.CompareNe => "~=",
            BinaryOperation.CompareEq => "==",
            BinaryOperation.CompareGe => ">=",
            BinaryOperation.CompareGt => ">",
            BinaryOperation.CompareLe => "<=",
            BinaryOperation.CompareLt => "<",
            BinaryOperation.And => "and",
            BinaryOperation.Or => "or",
            _ => throw new DecompilerException(Stage.Lifter, "'BinaryOperationChar' got unexpected binary operation"),
        };
    }

    public static BinaryOperation GetBinaryOperation(OpCode code)
    {
        return code switch
        {
            OpCode.ADDK or OpCode.ADD => BinaryOperation.Add,
            OpCode.SUBK or OpCode.SUB => BinaryOperation.Subtract,
            OpCode.MULK or OpCode.MUL => BinaryOperation.Mulitply,
            OpCode.DIVK or OpCode.DIV => BinaryOperation.Divide,
            OpCode.MODK or OpCode.MOD => BinaryOperation.Modulus,
            OpCode.POWK or OpCode.POW => BinaryOperation.Power,
            OpCode.CONCAT => BinaryOperation.Concat,
            OpCode.JUMPIFEQ => BinaryOperation.CompareNe,
            OpCode.JUMPIFNOTEQ or OpCode.JUMPXEQKNIL or OpCode.JUMPXEQKB or OpCode.JUMPXEQKN or OpCode.JUMPXEQKS => BinaryOperation.CompareEq,
            OpCode.JUMPIFLE => BinaryOperation.CompareGe,
            OpCode.JUMPIFLT => BinaryOperation.CompareGt,
            OpCode.JUMPIFNOTLE => BinaryOperation.CompareLe,
            OpCode.JUMPIFNOTLT => BinaryOperation.CompareLt,
            OpCode.ORK or OpCode.OR => BinaryOperation.Or,
            OpCode.ANDK or OpCode.AND => BinaryOperation.And,
            _ => throw new DecompilerException(Stage.Lifter, "'GetBinaryOperation' got unexpected operation code"),
        };
    }
}
