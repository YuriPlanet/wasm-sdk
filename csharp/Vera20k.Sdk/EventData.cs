namespace Vera20k;

public enum OrderDispatchState { NotDispatched = 0, ReceiverResults = 1, Cancelled = 2 }

/// <summary>One standard-seat order receipt. Applied commands may have later effects.</summary>
public readonly struct OrderDispatchReceipt
{
    public readonly uint SubmitFrame, Ordinal, DispatchFrame;
    public readonly ushort Requested, Applied, Refused;
    public readonly OrderDispatchState State;
    /// <summary>Product serial when supplied by the engine, otherwise zero.</summary>
    public readonly long ProductEntity;

    internal OrderDispatchReceipt(in EventRecord record)
    {
        SubmitFrame = (uint)(record.Value >> 32);
        Ordinal = (uint)record.Value;
        DispatchFrame = (uint)record.Frame;
        Requested = (ushort)record.Value2;
        Applied = (ushort)(record.Value2 >> 16);
        Refused = (ushort)(record.Value2 >> 32);
        State = (OrderDispatchState)record.Id;
        ProductEntity = record.Other;
    }
}

public partial struct EventRecord
{
    public readonly bool TryGetOrderDispatch(out OrderDispatchReceipt receipt)
    {
        bool matches = Kind == EventKind.OrderDispatched;
        receipt = matches ? new OrderDispatchReceipt(in this) : default;
        return matches;
    }

    public readonly string ArgsText => Sim.Text(Args);
    public readonly string EntryName => ArgsText;
    public readonly string IniValue => ArgsText;
    public readonly bool IsGeneral => Subject == Refs.Global;
    public readonly string SectionName => IsGeneral ? RulesSections.General : Sim.NameOf(Types.Kind(Subject), Types.Id(Subject));
}

public static unsafe partial class Sim
{
    public static void Fail(string reason)
    {
        Log(reason);
        throw new System.InvalidOperationException(reason);
    }
}
