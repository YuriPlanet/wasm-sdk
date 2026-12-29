using System;
using System.Runtime.InteropServices;
namespace Vera20k;

[StructLayout(LayoutKind.Explicit, Size = 72)]
public struct ActionParams
{
    public const int ByteSize = 72;
    [FieldOffset(0)] public int Id;
    [FieldOffset(4)] public int Arg;
    [FieldOffset(8)] public int Arg2;
    [FieldOffset(12)] public int Reserved;
    [FieldOffset(16)] public long Value;
    [FieldOffset(24)] public long Value2;
    [FieldOffset(32)] public long Cell;
    [FieldOffset(40)] public long House;
    [FieldOffset(48)] public long Other;
    [FieldOffset(56)] public int Text;
    [FieldOffset(60)] public int TextLength;
    [FieldOffset(64)] public int Extra;
    [FieldOffset(68)] public int ExtraLength;
}

[StructLayout(LayoutKind.Explicit, Size = 16)]
public struct Clause
{
    public const int ByteSize = 16;
    [FieldOffset(0)] public byte Subject;
    [FieldOffset(1)] public byte Op;
    [FieldOffset(2)] public byte Scope;
    [FieldOffset(3)] public byte Reserved;
    [FieldOffset(4)] public int Prop;
    [FieldOffset(8)] public long Value;
}

[StructLayout(LayoutKind.Explicit, Size = 64)]
public struct QueryHeader
{
    public const int ByteSize = 64;
    [FieldOffset(0)] public QueryScope Scope;
    [FieldOffset(4)] public QueryArea Area;
    [FieldOffset(8)] public long Cell;
    [FieldOffset(16)] public int Radius;
    [FieldOffset(20)] public int Height;
    [FieldOffset(24)] public long Type;
    [FieldOffset(32)] public long Owner;
    [FieldOffset(40)] public long Viewpoint;
    [FieldOffset(48)] public long After;
    [FieldOffset(56)] public int ClauseCount;
    [FieldOffset(60)] public int Reserved;
}

[StructLayout(LayoutKind.Explicit, Size = 16)]
public struct FindResult
{
    public const int ByteSize = 16;
    [FieldOffset(0)] public int Count;
    [FieldOffset(4)] public int Reserved;
    [FieldOffset(8)] public long Next;
}

[StructLayout(LayoutKind.Explicit, Size = 32)]
public struct TriggerHeader
{
    public const int ByteSize = 32;
    [FieldOffset(0)] public long House;
    [FieldOffset(8)] public TagRepeat Repeat;
    [FieldOffset(12)] public int Difficulty;
    [FieldOffset(16)] public int Flags;
    [FieldOffset(20)] public int DecideKey;
    [FieldOffset(24)] public int EventCount;
    [FieldOffset(28)] public int ActionCount;
}

[StructLayout(LayoutKind.Explicit, Size = 32)]
public struct EventDef
{
    public const int ByteSize = 32;
    [FieldOffset(0)] public EventKind Kind;
    [FieldOffset(4)] public Op Op;
    [FieldOffset(8)] public int Interval;
    [FieldOffset(12)] public int Id;
    [FieldOffset(16)] public long Value;
    [FieldOffset(24)] public int ClauseCount;
    [FieldOffset(28)] public int Reserved;
}

[StructLayout(LayoutKind.Explicit, Size = 80)]
public struct ActionDef
{
    public const int ByteSize = 80;
    [FieldOffset(0)] public ActionKind Kind;
    [FieldOffset(4)] public int Target;
    [FieldOffset(8)] public ActionParams Params;
}

[StructLayout(LayoutKind.Explicit, Size = 120)]
public partial struct EventRecord
{
    public const int ByteSize = 120;
    [FieldOffset(0)] public int Key;
    [FieldOffset(4)] public EventKind Kind;
    [FieldOffset(8)] public long Trigger;
    [FieldOffset(16)] public long Holder;
    [FieldOffset(24)] public long Subject;
    [FieldOffset(32)] public long Other;
    [FieldOffset(40)] public long House;
    [FieldOffset(48)] public long Projectile;
    [FieldOffset(56)] public long Modifier;
    [FieldOffset(64)] public long Cell;
    [FieldOffset(72)] public long Value;
    [FieldOffset(80)] public long Value2;
    [FieldOffset(88)] public int Id;
    [FieldOffset(92)] public int Frame;
    [FieldOffset(96)] public int X;
    [FieldOffset(100)] public int Y;
    [FieldOffset(104)] public int Z;
    [FieldOffset(108)] public int Args;
    [FieldOffset(112)] public int Target;
    [FieldOffset(116)] public int Reserved;
}

[StructLayout(LayoutKind.Explicit, Size = 160)]
public struct DecideRecord
{
    public const int ByteSize = 160;
    [FieldOffset(0)] public EventRecord Event;
    [FieldOffset(120)] public long Native;
    [FieldOffset(128)] public long Previous;
    [FieldOffset(136)] public long Result;
    [FieldOffset(144)] public int Handled;
    [FieldOffset(148)] public int Area;
    [FieldOffset(152)] public int AreaCapacity;
    [FieldOffset(156)] public int PreviousLength;
}

[StructLayout(LayoutKind.Explicit, Size = 32)]
public struct ClientEventRecord
{
    public const int ByteSize = 32;
    [FieldOffset(0)] public ClientEvent Kind;
    [FieldOffset(4)] public int Source;
    public readonly ClientSource Sender => (ClientSource)Source;
    public readonly bool TryGetDragPosition(out int x, out int y)
    {
        if (Kind is ClientEvent.DragStarted or ClientEvent.DragMoved)
        {
            x = Id;
            y = Value;
            return true;
        }
        x = y = 0;
        return false;
    }
    public readonly bool DragReleased => Kind == ClientEvent.DragEnded && Value == 1;
    [FieldOffset(8)] public long Reference;
    [FieldOffset(16)] public int Id;
    [FieldOffset(20)] public int Value;
    [FieldOffset(24)] public int Data;
    [FieldOffset(28)] public int DataLength;

    /// <summary>Payload bytes are valid for the duration of the event callback.</summary>
    public readonly unsafe ReadOnlySpan<byte> Payload
    {
        get
        {
            if (Data == 0 || DataLength <= 0)
                return ReadOnlySpan<byte>.Empty;

            return new ReadOnlySpan<byte>((void*)Data, DataLength);
        }
    }

    public readonly bool TryGetSimulationEvent(out EventRecord record)
    {
        ReadOnlySpan<byte> payload = Payload;
        if (Kind != ClientEvent.SimEvent || payload.Length != EventRecord.ByteSize)
        {
            record = default;
            return false;
        }

        record = MemoryMarshal.Read<EventRecord>(payload);
        return true;
    }
}

[StructLayout(LayoutKind.Explicit, Size = 16)]
public struct PropValue
{
    public const int ByteSize = 16;
    [FieldOffset(0)] public Prop Prop;
    [FieldOffset(4)] public int Reserved;
    [FieldOffset(8)] public long Value;
}

[StructLayout(LayoutKind.Explicit, Size = 48)]
public struct ProjectileSpec
{
    public const int ByteSize = 48;
    public const int AbsoluteOrigin = 1;
    [FieldOffset(0)] public int ProjectileType;
    [FieldOffset(4)] public int Weapon;
    [FieldOffset(8)] public long Target;
    [FieldOffset(16)] public long Data0;
    [FieldOffset(24)] public long Data1;
    [FieldOffset(32)] public int Flags;
    [FieldOffset(36)] public int X;
    [FieldOffset(40)] public int Y;
    [FieldOffset(44)] public int Z;
}
