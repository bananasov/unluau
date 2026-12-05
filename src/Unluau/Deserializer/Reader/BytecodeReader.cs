// Copyright (c) Valence. All Rights Reserved.
// Licensed under the Apache License, Version 2.0

using System.Text;

namespace Unluau.Deserializer.Reader;

/// <summary>
/// Initializes a new BytecodeReader reading from the specified stream.
/// </summary>
public class BytecodeReader(Stream stream)
{
    private static readonly Encoding ASCII = Encoding.ASCII;

    private readonly BinaryReader Reader = new(stream);

    /// <summary>
    /// The given stream.
    /// </summary>
    public Stream Stream { get; set; } = stream;

    /// <summary>
    /// The length of the stream.
    /// </summary>
    public long Length => Stream.Length;


    /// <summary>
    /// The current position of the stream.
    /// </summary>
    public long Position
    {
        get => Reader.BaseStream.Position;
        set => Reader.BaseStream.Position = value;
    }

    /// <summary>
    /// Initializes a new BytecodeReader reading from the specified byte array.
    /// </summary>
    public BytecodeReader(byte[] bytes) : this(new MemoryStream(bytes)) { }

    /// <summary>
    /// Reads a one-byte boolean value.
    /// </summary>
    public bool ReadBoolean()
    {
        byte boolean = Reader.ReadByte();

        if (boolean == 0 || boolean == 1)
            return Convert.ToBoolean(boolean);
        else
            throw new InvalidDataException($"ReadBoolean encountered non-boolean value: 0x{boolean:X2}");
    }

    /// <summary>
    /// Reads a 3 byte integer.
    /// </summary>
    public int ReadInt32() => Reader.ReadInt32();

    /// <summary>
    /// Reads a float.
    /// </summary>
    public float ReadSingle() => Reader.ReadSingle();

    /// <summary>
    /// Reads a 3 byte unsigned integer.
    /// </summary>
    public uint ReadUInt32() => Reader.ReadUInt32();

    /// <summary>
    /// Reads a compressed unsigned 32 bit integer.
    /// </summary>
    public uint ReadUInt32Compressed()
    {
        uint result = 0;
        int shift = 0;

        byte b;

        do
        {
            b = ReadByte();
            result |= (uint)((b & 0x7F) << shift);
            shift += 7;
        } while ((b & 0x80) > 0);

        return result;
    }

    /// <summary>
    /// Reads a compressed 32 bit integer.
    /// </summary>
    public int ReadInt32Compressed() => (int)ReadUInt32Compressed();

    /// <summary>
    /// Reads a compressed unsigned 64 bit integer.
    /// </summary>
    public ulong ReadUInt64Compressed()
    {
        ulong result = 0;
        int shift = 0;

        byte b;

        do
        {
            b = ReadByte();
            result |= (ulong)(b & 0x7F) << shift;
            shift += 7;
        } while ((b & 0x80) > 0);

        return result;
    }

    /// <summary>
    /// Reads a one-byte unsigned integer.
    /// </summary>
    public byte ReadByte() => Reader.ReadByte();

    /// <summary>
    /// Reads an array of one-byte unsigned integers from the specified offset without advancing the stream.
    /// </summary>
    public byte[] ReadBytes(int count)
    {
        byte[] result = Reader.ReadBytes(count);

        if (result.Length != count)
            throw new EndOfStreamException("Remaining size of stream was smaller than requested number of bytes.");
        return result;
    }

    /// <summary>
    /// Reads a two-byte signed integer.
    /// </summary>
    public short ReadInt16() => Reader.ReadInt16();

    /// <summary>
    /// Reads a two-byte unsigned integer.
    /// </summary>
    public ushort ReadUInt16() => Reader.ReadUInt16();

    /// <summary>
    /// Reads a 64 bit integer.
    /// </summary>
    public double ReadDouble() => Reader.ReadDouble();

    /// <summary>
    /// Reads a 64 bit unsigned integer.
    /// </summary>
    public double ReadU64() => Reader.ReadUInt64();

    /// <summary>
    /// Reads an ASCII string with the specified length in bytes.
    /// </summary>
    public string ReadASCII(int length)
    {
        byte[] bytes = ReadBytes(length);
        return ASCII.GetString(bytes);
    }

    public int Peek() => Reader.PeekChar();
}
