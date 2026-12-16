using System;

namespace Vera20k;

public sealed unsafe partial class Order
{
    public Command Command;
    public long Target;
    public long Value;
    public ReadOnlyMemory<long> Units;
    public Order(Command command, long target, long value, ReadOnlyMemory<long> units)
    {
        Command = command; Target = target; Value = value; Units = units;
    }
    public Order(Command command, long target = 0, long value = 0, params ReadOnlySpan<long> units)
        : this(command, target, value, units.IsEmpty ? ReadOnlyMemory<long>.Empty : units.ToArray()) { }
    public static Order Move(long cell, params ReadOnlySpan<long> units) => new(Command.Move, cell, 0, units);
    public static Order Attack(long target, params ReadOnlySpan<long> units) => new(Command.Attack, target, 0, units);
    public static Order Stop(params ReadOnlySpan<long> units) => new(Command.Stop, 0, 0, units);
    public static Order QueueProduction(long type) => new(Command.QueueProduction, 0, type);
    internal int EncodedSize => 24 + Units.Length * 8;
    public int Encode(Span<byte> destination)
    {
        if (Units.Length > MaxUnits) return 0;
        int size = EncodedSize;
        if (destination.Length < size) return 0;
        ReadOnlySpan<long> units = Units.Span;
        fixed (byte* pointer = destination)
        {
            *(int*)pointer = (int)Command;
            *(int*)(pointer + 4) = units.Length;
            *(long*)(pointer + 8) = Target;
            *(long*)(pointer + 16) = Value;
            for (int i = 0; i < units.Length; i++) *(long*)(pointer + 24 + i * 8) = units[i];
        }
        return size;
    }
    public byte[] Encode()
    {
        if (Units.Length > MaxUnits) return [];
        byte[] bytes = GC.AllocateUninitializedArray<byte>(EncodedSize);
        Encode(bytes);
        return bytes;
    }
}
