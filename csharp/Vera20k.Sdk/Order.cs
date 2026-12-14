namespace Vera20k;

public sealed unsafe partial class Order
{
    public Command Command;
    public long Target;
    public long Value;
    public long[] Units;
    public Order(Command command, long target = 0, long value = 0, params long[] units)
    {
        Command = command; Target = target; Value = value; Units = units;
    }
    public static Order Move(long cell, params long[] units) => new(Command.Move, cell, 0, units);
    public static Order Attack(long target, params long[] units) => new(Command.Attack, target, 0, units);
    public static Order Stop(params long[] units) => new(Command.Stop, 0, 0, units);
    public static Order QueueProduction(long type) => new(Command.QueueProduction, 0, type);
    public byte[] Encode()
    {
        if (Units.Length > MaxUnits) return new byte[0];
        byte[] bytes = new byte[24 + Units.Length * 8];
        fixed (byte* pointer = bytes)
        {
            *(int*)pointer = (int)Command;
            *(int*)(pointer + 4) = Units.Length;
            *(long*)(pointer + 8) = Target;
            *(long*)(pointer + 16) = Value;
            for (int i = 0; i < Units.Length; i++) *(long*)(pointer + 24 + i * 8) = Units[i];
        }
        return bytes;
    }
}
