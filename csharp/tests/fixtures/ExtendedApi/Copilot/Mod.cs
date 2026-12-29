using System;
using Vera20k;

public sealed class Mod : CopilotModule
{
    public override void OnFrame()
    {
        if (new Factory(6, FactoryKind.Aircraft).Waiting != 3 || Factory.Native(6).Queued != 4) return;
        if (Trigger.On(EventKind.OrderSucceeded).Enqueue(23).Create() != 44) return;
        Span<byte> bytes = stackalloc byte[224];
        if (Copilot.SnapshotCapture(bytes[..8], out int n) != Status.Refused || n != 224 ||
            Copilot.SnapshotCapture(bytes, out n) != Status.Ok) return;
        var snapshot = new SeatSnapshot(bytes[..n]);
        if (!snapshot.IsValid || snapshot.Frame != 33 || snapshot.Seat != Refs.House(2) || snapshot.Reference(0) != 91 ||
            snapshot.House(Prop.Money, out long money) != Status.Ok || money != 999 ||
            snapshot.Object(0, Prop.VisibleBombAttachment, out long visible) != Status.Refused || visible != 0 ||
            new SeatSnapshot(bytes[..223]).IsValid) return;
        if (Copilot.Intents(bytes, out n) != Status.Ok) return;
        var intents = new CopilotIntents(bytes[..n]);
        if (!intents.IsValid || intents.Actor(0) != 91 || intents.Generation != 17 ||
            !intents.TryGetBeacon(0, out var beacon) || beacon.Target != BeaconTarget.Cell || beacon.Payload != Refs.Cell(3, 4)) return;
        var order = Order.Harvest(new long[] { 91 }, Refs.Cell(3, 4));
        if (Copilot.OrderAt(Sim.Frame(), 2, order) != OrderAdmission.Queued) return;
        long ticket = Copilot.AsyncSubmit(order);
        if (ticket == 4294967300L && Copilot.AsyncReceipt(ticket, true) == ReceiptState.Applied) Sim.Log("copilot ok");
    }
}
