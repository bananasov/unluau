// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using Serilog;
using Unluau.Deserializer.Models;
using Unluau.Deserializer.Reader;
using Unluau.Utilities;

namespace Unluau.Deserializer;

public class BytecodeDeserializer(Stream stream, OpCodeEncoding encoding)
{
    private readonly BytecodeReader reader = new(stream);
    private byte version, typesVersion;
    private readonly OpCodeEncoding encoding = encoding;

    private const byte MinVersion = 3, MaxVersion = 6; // [3..6]
    private const byte TypeVersion = 1;

    public Chunk Deserialize()
    {
        Chunk chunk = new Chunk();

        version = reader.ReadByte();

        // The rest of the bytecode is the error message
        if (version == 0)
            throw new DecompilerException(Stage.Deserializer, reader.ReadASCII((int)(reader.Stream.Length - 1)));

        // Make sure we have a valid bytecode version (so in range)
        if (version < MinVersion || version > MaxVersion)
            throw new DecompilerException(Stage.Deserializer, $"Bytecode version mismatch, expected version {MinVersion}...{MaxVersion}, got {version}");

        if (version >= 4)
            typesVersion = reader.ReadByte();

        var strings = ReadStrings();
        if (typesVersion == 3) // userdatatype remapping (tv3)
        {
            // int userdataTypeLimit = (64 + 32) - 64;
            // int[] userdataRemapping = new int[(64 + 32) - 64];
            byte index = reader.ReadByte();
            while (index != 0)
            {
                reader.ReadInt32Compressed();

                index = reader.ReadByte();
            }
        }
        chunk.Functions = ReadFunctions(strings);
        chunk.MainIndex = reader.ReadInt32Compressed(); //;

        return chunk;
    }

    private IList<string> ReadStrings()
    {
        int size = reader.ReadInt32Compressed();

        IList<string> strings = [with(size)];

        Log.Debug($"Reading {size} strings from the string table");

        /*while (strings.Count < size)
        {
            int stringSize = reader.ReadInt32Compressed();

            // Really stupid check, but Luau seems to have an issue where '\n' is added before 'GetService'.
/*                if (stringSize == 13 && reader.Peek() == 10)
                stringSize = reader.ReadInt32Compressed();*/


            /*strings.Add(reader.ReadASCII(stringSize));
        }*/

        for (int i = 1; i <= size; i++)
        {
            strings.Add(reader.ReadASCII(reader.ReadInt32Compressed()));
        }

        return strings;
    }

    // Function used to read a string from the string table. Not used in the actual string table.
    private string ReadString(IList<string> strings)
    {
        int id = reader.ReadInt32Compressed();

        return id == 0 || id > strings.Count ? string.Empty : strings[id - 1];
    }

    private IList<Function> ReadFunctions(IList<string> strings)
    {
        int size = reader.ReadInt32Compressed();

        IList<Function> functions = [with(size)];

        Log.Debug($"Reading {size} functions from main bytecode pool");

        while (functions.Count < size)
            if (version >= 12)
            {
                // prototype/function size
                _ = reader.ReadInt32Compressed();
            }

            functions.Add(ReadFunction(functions, strings));

        return functions;
    }

    private Function ReadFunction(IList<Function> functions, IList<string> strings)
    {
        Function function = new Function
        {
            Id = functions.Count
        };

        Log.Debug("Reading basic function prototype information");

        function.MaxStackSize = reader.ReadByte();
        function.Parameters = reader.ReadByte();
        function.MaxUpvalues = reader.ReadByte();
        function.Upvalues = [with(function.MaxUpvalues)];
        function.IsVararg = reader.ReadByte() == 1;

        if (version >= 4)
        {
            function.Flags = reader.ReadByte();
            //Log.Debug(reader.Stream.Position.ToString());
            int typesSize = reader.ReadInt32Compressed();
            reader.Position += typesSize;
            //Log.Debug(reader.Stream.Position.ToString());
            if (typesVersion == 1)
            {


                if (typesSize > 0 && typesVersion == TypeVersion)
                {
                    //function.Types = reader.ReadBytes(typesSize);

                    /*int headersize = typesSize > 127 ? 4 : 3;
                    int[] typeinfo = new int[headersize + typesSize];
                    function.Types = typeinfo;

                    if (headersize == 4)
                    {
                        function.Types[0] = (typesSize & 127);
                        function.Types[1] = typesSize >> 7;
                        function.Types[2] = 0;
                        function.Types[3] = 0;
                    }
                    else
                    {
                        function.Types[0] = typesSize;
                        function.Types[1] = 0;
                        function.Types[2] = 0;
                    }*/


                    // Todo: remove these retarded assert function defs
                    //Debug.Assert(typesSize == 2 + function.Parameters);
                    //Debug.Assert(function.Types[0] == (int)BytecodeTypes.Function);
                    //Debug.Assert(function.Types[1] == function.Parameters);
                }
            }
            /*else if (typesVersion == 2 || typesVersion == 3)
            {

            }*/
        }

        function.Instructions = ReadInstructions();
        function.Constants = ReadConstants(strings);
        function.Functions = ReadFunctions();
        function.GlobalFunctions = functions;

        function.LineDefined = reader.ReadInt32Compressed();
        function.DebugName = ReadString(strings);

        function.LineInfo = ReadLineInfo(function.Instructions.Count);
        function.DebugInfo = ReadDebugInfo(strings);

        return function;
    }

    private IList<Instruction> ReadInstructions()
    {
        int size = reader.ReadInt32Compressed();
        IList<Instruction> instructions = [with(size)];

        Log.Debug($"Reading {size} instructions from function prototype body");

        while (instructions.Count < size)
        {
            Instruction instruction = new Instruction(reader.ReadUInt32(), encoding);
            OpProperties properties = instruction.GetProperties();

            // Note: Sometimes we get NOPs...
            if (properties.Code == OpCode.NOP)
                Log.Warning($"Encountered unexpected NOP instruction.");

            instructions.Add(instruction);

            if (properties.HasAux)
                instructions.Add(new Instruction(reader.ReadUInt32()));
        }

        return instructions;
    }

    private IList<Constant> ReadConstants(IList<string> strings)
    {
        int size = reader.ReadInt32Compressed();
        IList<Constant> constants = [with(size)];

        Log.Debug($"Reading {size} constants from function prototype body");

        while (constants.Count < size)
            constants.Add(ReadConstant(strings, constants));

        return constants;
    }

    private Constant ReadConstant(IList<string> strings, IList<Constant> constants)
    {
        int c = reader.ReadByte();

        if (!Enum.IsDefined(typeof(ConstantType), c))
            throw new DecompilerException(Stage.Deserializer, $"Constant is not defined ({c})");

        ConstantType constantType = (ConstantType)c;

        switch (constantType)
        {
            case ConstantType.Nil:
                return new NilConstant();
            case ConstantType.Bool:
                return new BoolConstant(reader.ReadBoolean());
            case ConstantType.Number:
                return new NumberConstant(reader.ReadDouble());
            case ConstantType.String:
                return new StringConstant(ReadString(strings));
            case ConstantType.Import:
                uint id = reader.ReadUInt32();
                int count = (int)(id >> 30);

                IList<StringConstant> names = [with(count)];

                if (count > 0)
                    names.Add((StringConstant)constants[(int)(id >> 20) & 1023]);

                if (count > 1)
                    names.Add((StringConstant)constants[(int)(id >> 10) & 1023]);

                if (count > 2)
                    names.Add((StringConstant)constants[(int)(id >> 0) & 1023]);

                return new ImportConstant(names);
            case ConstantType.Table:
                int size = reader.ReadInt32Compressed();
                IList<Constant> keys = [with(size)];

                while (keys.Count < size)
                    keys.Add(constants[reader.ReadInt32Compressed()]);

                return new TableConstant(keys);
            case ConstantType.Closure:
                return new ClosureConstant(reader.ReadInt32Compressed());
            case ConstantType.Vector:
                return new VectorConstant(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
            case ConstantType.TableWithConstants:
            {
                int entryCount = reader.ReadInt32Compressed();
                IList<TableConstantEntry> entries = [with(entryCount)];

                while (entries.Count < entryCount)
                {
                    Constant key = constants[reader.ReadInt32Compressed()];
                    int valueIndex = reader.ReadInt32();
                    Constant? value = valueIndex >= 0 ? constants[valueIndex] : null;

                    entries.Add(new TableConstantEntry(key, value));
                }

                return new TableWithConstantsConstant(entries);
            }
            case ConstantType.ClassShape:
            {
                StringConstant name = (StringConstant)constants[reader.ReadInt32Compressed()];
                byte numPrivateInstanceProps = reader.ReadByte();
                byte numPrivateStaticProps = reader.ReadByte();

                int numProperties = reader.ReadInt32Compressed();
                int numMethods = reader.ReadInt32Compressed();

                int publicPropertyCount = numProperties - numPrivateInstanceProps;
                IList<StringConstant> propertyNames = [with(publicPropertyCount)];
                while (propertyNames.Count < publicPropertyCount)
                    propertyNames.Add((StringConstant)constants[reader.ReadInt32Compressed()]);

                int publicMethodCount = numMethods - numPrivateStaticProps;
                IList<StringConstant> methodNames = [with(publicMethodCount)];
                while (methodNames.Count < publicMethodCount)
                    methodNames.Add((StringConstant)constants[reader.ReadInt32Compressed()]);

                return new ClassShapeConstant(name, numPrivateInstanceProps, numPrivateStaticProps, propertyNames, methodNames);
            }
            case ConstantType.VectorD:
                return new VectorDConstant(reader.ReadDouble(), reader.ReadDouble(), reader.ReadDouble(), reader.ReadDouble());
            case ConstantType.IntegerDeprecated:
                throw new DecompilerException(Stage.Deserializer, "Integer constants are deprecated and no longer supported");
        }

        // Should never happen
        throw new DecompilerException(Stage.Deserializer, $"No constant returned for type ({constantType})");
    }

    private IList<int> ReadFunctions()
    {
        int size = reader.ReadInt32Compressed();
        IList<int> newFunctions = [with(size)];

        while (newFunctions.Count < size)
            newFunctions.Add(reader.ReadInt32Compressed());

        return newFunctions;
    }

    private LineInfo? ReadLineInfo(int instructions)
    {
        LineInfo? lineInfo = null;

        // Line info needs to be enabled
        if (reader.ReadBoolean())
        {
            Log.Debug("Line information is enabled, reading.");

            lineInfo = new LineInfo
            {
                LineGapLog = reader.ReadByte()
            };

            int intervals = ((instructions - 1) >> lineInfo.LineGapLog) + 1;

            lineInfo.LineInfoList = [with(instructions)];

            byte lastOffset = 0;
            while (lineInfo.LineInfoList.Count < instructions)
            {
                lastOffset += reader.ReadByte();
                lineInfo.LineInfoList.Add(lastOffset);
            }

            lineInfo.AbsLineInfoList = [with(instructions)];

            int lastLine = 0;
            while (lineInfo.AbsLineInfoList.Count < intervals)
            {
                lastLine += reader.ReadInt32();
                lineInfo.AbsLineInfoList.Add(lastLine);
            }
        }
        else
            Log.Debug("Line information is disabled, skipping.");

        return lineInfo;
    }

    private DebugInfo? ReadDebugInfo(IList<string> strings)
    {
        DebugInfo? debugInfo = null;

        // Line info needs to be enabled
        if (reader.ReadBoolean())
        {
            Log.Debug("Debug information is enabled, reading.");

            debugInfo = new DebugInfo();

            int sizeVars = reader.ReadInt32Compressed();
            IList<LocalVariable> localVariables = [with(sizeVars)];

            while (localVariables.Count < sizeVars)
            {
                LocalVariable variable = new LocalVariable
                {
                    Name = ReadString(strings),
                    StartPc = reader.ReadInt32Compressed(),
                    EndPc = reader.ReadInt32Compressed(),
                    Slot = reader.ReadByte()
                };

                localVariables.Add(variable);
            }

            int sizeUpvals = reader.ReadInt32Compressed();
            IList<string> upvalues = [with(sizeUpvals)];

            while (upvalues.Count < sizeUpvals)
                upvalues.Add(ReadString(strings));

            debugInfo.Locals = localVariables;
            debugInfo.Upvalues = upvalues;
        }
        else
            Log.Debug("Debug information is disabled, skipping.");

        return debugInfo;
    }
}
