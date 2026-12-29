using System;

namespace Vera20k;

/// <summary>Simulation guest for a host-selected standard player seat.</summary>
public abstract class CopilotModule : BotModule { }

public enum OrderAdmission : long
{
    Queued = 1, Duplicate = 2, Backpressure = 3, StaleFrame = 4, SequenceGap = 5, Conflict = 6
}

public enum AsyncSubmission : long { Busy = -1, Backpressure = -2, Stale = -3, Revoked = -4 }
public enum ReceiptState : long
{
    Queued = 1, Sealed = 2, Executing = 3, Applied = 4, Refused = 5, Cancelled = 6, Indeterminate = 7
}

/// <summary>Provisional standard player API. Read Sim.LastStatus before interpreting a result.</summary>
public static unsafe class Copilot
{
    /// <summary>On a short buffer, returns Refused and reports the required size without a partial copy.</summary>
    public static Status SnapshotCapture(Span<byte> destination, out int length)
    {
        int size = 0;
        fixed (byte* pointer = destination)
            Sim.Check(CopilotImports.SnapshotCapture((int)pointer, destination.Length, (int)&size));
        length = size;
        return Sim.LastStatus;
    }

    public static Status Intents(Span<byte> destination, out int length)
    {
        int size = 0;
        fixed (byte* pointer = destination)
            Sim.Check(CopilotImports.CopilotIntents((int)pointer, destination.Length, (int)&size));
        length = size;
        return Sim.LastStatus;
    }

    /// <summary>Admission for a zero-based ordinal in the current frame. Queued does not imply execution.</summary>
    public static OrderAdmission OrderAt(int frame, int ordinal, Order order)
        => (OrderAdmission)Submit(order, false, frame, ordinal);

    /// <summary>Worker only. Positive values are tickets, negative values are AsyncSubmission codes.</summary>
    public static long AsyncSubmit(Order order) => Submit(order, true, 0, 0);

    private static long Submit(Order order, bool worker, int frame, int ordinal)
    {
        if (ordinal < 0 || order.Units.Length > Order.MaxUnits)
        {
            Sim.Check((int)Status.Refused);
            return 0;
        }
        int size = order.EncodedSize;
        Span<byte> bytes = size <= 1024 ? stackalloc byte[size] : GC.AllocateUninitializedArray<byte>(size);
        int length = order.Encode(bytes);
        long value = 0;
        fixed (byte* pointer = bytes)
            Sim.Check(worker ? CopilotImports.AsyncSubmit((int)pointer, length, (int)&value)
                : CopilotImports.OrderAt(frame, ordinal, (int)pointer, length, (int)&value));
        return Sim.LastStatus == Status.Ok ? value : 0;
    }

    public static ReceiptState AsyncReceipt(long ticket, bool acknowledge = false)
    {
        long value = 0;
        Sim.Check(CopilotImports.AsyncReceipt(ticket, acknowledge ? 1 : 0, (int)&value));
        return Sim.LastStatus == Status.Ok ? (ReceiptState)value : default;
    }
}
