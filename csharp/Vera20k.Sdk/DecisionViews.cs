using System;
using System.Buffers.Binary;
namespace Vera20k;

/// <summary>A bounded view valid during the decision callback.</summary>
public ref struct ProjectilePlanEntry
{
    public const int ByteSize = 48;
    private Span<byte> data;
    internal ProjectilePlanEntry(Span<byte> bytes) { data = bytes; }
    public bool IsValid => data.Length == ByteSize;
    public const int ORIGIN_ABSOLUTE = 1;
    public int ProjectileType
    {
        get => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(0));
        set => BinaryPrimitives.WriteInt32LittleEndian(data.Slice(0), value);
    }
    public int Weapon
    {
        get => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(4));
        set => BinaryPrimitives.WriteInt32LittleEndian(data.Slice(4), value);
    }
    public long Target
    {
        get => BinaryPrimitives.ReadInt64LittleEndian(data.Slice(8));
        set => BinaryPrimitives.WriteInt64LittleEndian(data.Slice(8), value);
    }
    public long Data0
    {
        get => BinaryPrimitives.ReadInt64LittleEndian(data.Slice(16));
        set => BinaryPrimitives.WriteInt64LittleEndian(data.Slice(16), value);
    }
    public long Data1
    {
        get => BinaryPrimitives.ReadInt64LittleEndian(data.Slice(24));
        set => BinaryPrimitives.WriteInt64LittleEndian(data.Slice(24), value);
    }
    public int Flags
    {
        get => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(32));
        set => BinaryPrimitives.WriteInt32LittleEndian(data.Slice(32), value);
    }
    public int OriginX
    {
        get => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(36));
        set => BinaryPrimitives.WriteInt32LittleEndian(data.Slice(36), value);
    }
    public int OriginY
    {
        get => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(40));
        set => BinaryPrimitives.WriteInt32LittleEndian(data.Slice(40), value);
    }
    public int OriginZ
    {
        get => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(44));
        set => BinaryPrimitives.WriteInt32LittleEndian(data.Slice(44), value);
    }
    public void Clear() => data.Clear();
    public void CopyFrom(ProjectilePlanEntry other) => other.data.CopyTo(data);
}

/// <summary>A bounded view valid during the decision callback.</summary>
public ref struct ProjectileStep
{
    public const int ByteSize = 56;
    private Span<byte> data;
    internal ProjectileStep(Span<byte> bytes) { data = bytes; }
    public bool IsValid => data.Length == ByteSize;
    public const int DETONATE = 1;
    public const int SET_VELOCITY = 2;
    public const int SET_POSITION = 4;
    public const int SET_DATA = 8;
    public int Flags
    {
        get => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(0));
        set => BinaryPrimitives.WriteInt32LittleEndian(data.Slice(0), value);
    }
    public int VelocityX
    {
        get => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(8));
        set => BinaryPrimitives.WriteInt32LittleEndian(data.Slice(8), value);
    }
    public int VelocityY
    {
        get => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(12));
        set => BinaryPrimitives.WriteInt32LittleEndian(data.Slice(12), value);
    }
    public int VelocityZ
    {
        get => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(16));
        set => BinaryPrimitives.WriteInt32LittleEndian(data.Slice(16), value);
    }
    public int PositionX
    {
        get => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(24));
        set => BinaryPrimitives.WriteInt32LittleEndian(data.Slice(24), value);
    }
    public int PositionY
    {
        get => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(28));
        set => BinaryPrimitives.WriteInt32LittleEndian(data.Slice(28), value);
    }
    public int PositionZ
    {
        get => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(32));
        set => BinaryPrimitives.WriteInt32LittleEndian(data.Slice(32), value);
    }
    public long Data0
    {
        get => BinaryPrimitives.ReadInt64LittleEndian(data.Slice(40));
        set => BinaryPrimitives.WriteInt64LittleEndian(data.Slice(40), value);
    }
    public long Data1
    {
        get => BinaryPrimitives.ReadInt64LittleEndian(data.Slice(48));
        set => BinaryPrimitives.WriteInt64LittleEndian(data.Slice(48), value);
    }
    public void Clear() => data.Clear();
    public void CopyFrom(ProjectileStep other) => other.data.CopyTo(data);
}

/// <summary>A bounded view valid during the decision callback.</summary>
public ref struct MissionStepResult
{
    /// <summary>Queue no mission. Zero is the Sleep mission.</summary>
    public const int NoMission = -1;
    public const int ByteSize = 24;
    private Span<byte> data;
    internal MissionStepResult(Span<byte> bytes) { data = bytes; }
    public bool IsValid => data.Length == ByteSize;
    public long Target
    {
        get => BinaryPrimitives.ReadInt64LittleEndian(data.Slice(0));
        set => BinaryPrimitives.WriteInt64LittleEndian(data.Slice(0), value);
    }
    public long Destination
    {
        get => BinaryPrimitives.ReadInt64LittleEndian(data.Slice(8));
        set => BinaryPrimitives.WriteInt64LittleEndian(data.Slice(8), value);
    }
    public int Mission
    {
        get => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(16));
        set => BinaryPrimitives.WriteInt32LittleEndian(data.Slice(16), value);
    }
    public int Delay
    {
        get => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(20));
        set => BinaryPrimitives.WriteInt32LittleEndian(data.Slice(20), value);
    }
    public void Clear() => data.Clear();
    public void CopyFrom(MissionStepResult other) => other.data.CopyTo(data);
}

/// <summary>A bounded view valid during the decision callback.</summary>
public ref struct MoveStep
{
    public const int ByteSize = 16;
    private Span<byte> data;
    internal MoveStep(Span<byte> bytes) { data = bytes; }
    public bool IsValid => data.Length == ByteSize;
    public int Flags
    {
        get => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(0));
        set => BinaryPrimitives.WriteInt32LittleEndian(data.Slice(0), value);
    }
    public int Facing
    {
        get => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(4));
        set => BinaryPrimitives.WriteInt32LittleEndian(data.Slice(4), value);
    }
    public int Dx
    {
        get => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(8));
        set => BinaryPrimitives.WriteInt32LittleEndian(data.Slice(8), value);
    }
    public int Dy
    {
        get => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(12));
        set => BinaryPrimitives.WriteInt32LittleEndian(data.Slice(12), value);
    }
    public void Clear() => data.Clear();
    public void CopyFrom(MoveStep other) => other.data.CopyTo(data);
}

/// <summary>A bounded view valid during the decision callback.</summary>
public ref struct PathCell
{
    public const int ByteSize = 8;
    private Span<byte> data;
    internal PathCell(Span<byte> bytes) { data = bytes; }
    public bool IsValid => data.Length == ByteSize;
    public int X
    {
        get => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(0));
        set => BinaryPrimitives.WriteInt32LittleEndian(data.Slice(0), value);
    }
    public int Y
    {
        get => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(4));
        set => BinaryPrimitives.WriteInt32LittleEndian(data.Slice(4), value);
    }
    public long Cell => Refs.Cell(X, Y);
    public void Clear() => data.Clear();
    public void CopyFrom(PathCell other) => other.data.CopyTo(data);
}
