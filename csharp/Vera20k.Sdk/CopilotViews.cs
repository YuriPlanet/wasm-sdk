using System;
using System.Buffers.Binary;

namespace Vera20k;

/// <summary>Read-only view over a complete snapshot_capture v1 buffer. Keep its storage unchanged while reading.</summary>
public readonly ref struct SeatSnapshot
{
    public const int HeaderSize = 84, RowSize = 140, MaxRows = 32768;
    public const int MaxBytes = HeaderSize + RowSize * MaxRows;
    private readonly ReadOnlySpan<byte> data;
    public SeatSnapshot(ReadOnlySpan<byte> bytes) => data = bytes;
    private int I32(int offset) => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(offset));
    private long I64(int offset) => BinaryPrimitives.ReadInt64LittleEndian(data.Slice(offset));
    public bool IsValid => data.Length >= HeaderSize && I32(0) == 1 && (uint)I32(16) <= MaxRows &&
        data.Length == HeaderSize + I32(16) * RowSize;
    public uint Frame => (uint)I32(4);
    public long Seat => I64(8);
    public int Count => I32(16);
    public long Reference(int row) => (uint)row < (uint)Count ? I64(HeaderSize + row * RowSize) : Refs.None;

    private Status Read(int start, int field, out long value)
    {
        value = 0;
        if (field < 0) return Status.Unsupported;
        int offset = start + field * 12;
        var status = (Status)I32(offset + 8);
        if (status == Status.Ok) value = I64(offset);
        return status;
    }

    public Status House(Prop prop, out long value) => Read(24, prop switch
    {
        Prop.Money => 0, Prop.PowerOutput => 1, Prop.PowerDrain => 2, Prop.LowPower => 3,
        Prop.IsDefeated => 4, _ => -1
    }, out value);

    public Status Object(int row, Prop prop, out long value)
    {
        if ((uint)row >= (uint)Count) { value = 0; return Status.NotFound; }
        return Read(HeaderSize + row * RowSize + 8, prop switch
        {
            Prop.Owner => 0, Prop.Type => 1, Prop.Cell => 2, Prop.OnMap => 3, Prop.Visible => 4,
            Prop.Relation => 5, Prop.HealthPercent => 6, Prop.Mission => 7, Prop.Storage => 8,
            Prop.Kills => 9, Prop.VisibleBombAttachment => 10, _ => -1
        }, out value);
    }
}

[Flags]
public enum CopilotPermissions { None = 0, Production = 1, Placement = 2, Forces = 4, Abilities = 8, All = 15 }
public enum BeaconTarget { Unavailable, Entity, Cell, Region }

/// <summary>Read-only view over a complete copilot_intents v1 buffer. Check IsValid before accessing fields.</summary>
public readonly ref struct CopilotIntents
{
    public const int HeaderSize = 32, BeaconSize = 32, MaxBeacons = 64;
    public const int MaxBytes = HeaderSize + BeaconSize * MaxBeacons + 8 * SeatSnapshot.MaxRows;
    private readonly ReadOnlySpan<byte> data;
    public CopilotIntents(ReadOnlySpan<byte> bytes) => data = bytes;
    private int I32(int offset) => BinaryPrimitives.ReadInt32LittleEndian(data.Slice(offset));
    private long I64(int offset) => BinaryPrimitives.ReadInt64LittleEndian(data.Slice(offset));
    public bool IsValid => data.Length >= HeaderSize && I32(0) == 1 && (uint)BeaconCount <= MaxBeacons &&
        (uint)ActorCount <= SeatSnapshot.MaxRows && data.Length == HeaderSize + BeaconSize * BeaconCount + 8 * ActorCount;
    public uint Frame => (uint)I32(4);
    public ulong Generation => (ulong)I64(8);
    public CopilotPermissions Active => (CopilotPermissions)I32(16);
    public int BeaconCount => I32(20);
    public int ActorCount => I32(24);
    public long Actor(int index) => (uint)index < (uint)ActorCount
        ? I64(HeaderSize + BeaconCount * BeaconSize + index * 8) : Refs.None;
    public bool TryGetBeacon(int index, out CopilotBeacon beacon)
    {
        beacon = default;
        if ((uint)index >= (uint)BeaconCount) return false;
        int offset = HeaderSize + index * BeaconSize;
        beacon.Id = (ulong)I64(offset);
        beacon.Kind = I32(offset + 8);
        beacon.Priority = I32(offset + 12);
        beacon.Target = (BeaconTarget)I32(offset + 16);
        beacon.Payload = I64(offset + 24);
        return true;
    }
}

public struct CopilotBeacon
{
    public ulong Id;
    public int Kind;
    public int Priority;
    public BeaconTarget Target;
    /// <summary>Entity/cell reference or region packed as four low-to-high unsigned 16-bit fields (x, y, width, height).</summary>
    public long Payload;
}
