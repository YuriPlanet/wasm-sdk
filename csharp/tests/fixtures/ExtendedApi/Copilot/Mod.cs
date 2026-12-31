using System;
using Vera20k;

public sealed class Mod : CopilotModule
{
    private static bool CheckSeat()
    {
        for (int i = 0; i < 6; i++)
        {
            var factory = new Factory(Refs.House(2), (FactoryKind)i);
            if (factory.ProductEntity != 4294967296L + i || factory.QueuedCost != 500 + i) return false;
            long running = factory.RunningProduct;
            if (i is 2 or 3)
            {
                if (running != 100 + i || Sim.LastStatus != Status.Ok) return false;
            }
            else if (running != 0 || Sim.LastStatus != Status.Unsupported) return false;
        }
        if (Factory.Native(6).ProductEntity != 77 || Factory.Native(6).QueuedCost != 0 ||
            Sim.LastStatus != Status.Unsupported || Factory.Native(6).RunningProduct != 0 ||
            Sim.LastStatus != Status.Unsupported || new Factory(6, (FactoryKind)6).ProductEntity != 0 ||
            Sim.LastStatus != Status.Unsupported) return false;
        if (!Globals.IsCampaign() || !House.CiviliansEvacuated(Refs.House(2)) || Cell.OreStock(Refs.Cell(3, 4)) != 7 ||
            Techno.IncomingShotHoming(91) != -1 || Techno.EmpActive(91) || Sim.LastStatus != Status.Refused) return false;

        Span<long> output = stackalloc long[1];
        Query.Cells().DeploySiteAdmits(91, Refs.Type(NameKind.TechnoType, 7)).Page(output);
        if (Sim.LastStatus != Status.Ok) return false;
        Query.Objects().CanFireAtBy(91).Page(output);
        if (Sim.LastStatus != Status.Ok) return false;
        long superType = Refs.Type(NameKind.SuperWeapon, 4);
        Query.Cells().SuperTargetAdmits(superType).Where(Prop.CellVisible, Op.Eq, 1).Page(output);
        if (Sim.LastStatus != Status.Refused) return false;
        Query.Objects().Where(Prop.Health, Op.Gt, 0).SuperAffected(superType).Page(output);
        if (Sim.LastStatus != Status.Refused) return false;
        Query.Objects().SuperAffected(superType).WhereVariable(1, Op.Eq, 0).Page(output);
        if (Sim.LastStatus != Status.Refused) return false;
        Query.Objects().SuperTargetAdmits(superType).Page(output);
        if (Sim.LastStatus != Status.Refused) return false;
        Query.Cells().Near(Refs.Cell(3, 4), 6 * Cell.LeptonsPerCell).SuperTargetAdmits(superType).Page(output);
        if (Sim.LastStatus != Status.Ok) return false;
        Query.Objects().SuperAffected(superType).SuperCaptureEligible(superType)
            .Where(Prop.Owner, Op.Eq, Refs.House(2)).Page(output);
        if (Sim.LastStatus != Status.Ok) return false;
        Query.SuperWeapons().OfType(superType).OwnChronoEligible(91).Page(output);
        return Sim.LastStatus == Status.Ok;
    }

    public override void OnEvents(ReadOnlySpan<EventRecord> events)
    {
        if (events.Length == 4 && events[0].Kind == EventKind.SaleRefund && events[0].Value == 777 &&
            !events[0].TryGetOrderDispatch(out _) && events[1].Kind == EventKind.EngineerRepaired &&
            events[1].Other == 4294967300L && events[2].TryGetOrderDispatch(out var receipt) &&
            receipt.SubmitFrame == 0x80000001u && receipt.Ordinal == 0xf0000002u && receipt.DispatchFrame == 0x80000003u &&
            receipt.Requested == 7 && receipt.Applied == 5 && receipt.Refused == 2 && receipt.ProductEntity == 0 &&
            receipt.State == OrderDispatchState.ReceiverResults && events[3].TryGetOrderDispatch(out var single) &&
            single.ProductEntity == 4294967301L) Sim.Log("events ok");
    }

    public override void OnFrame()
    {
        if (!CheckSeat()) return;
        if (new Factory(6, FactoryKind.Aircraft).Waiting != 3 || Factory.Native(6).Queued != 4) return;
        if (Trigger.On(EventKind.OrderSucceeded).Enqueue(23).Create() != 44) return;
        if (Trigger.On(EventKind.OrderDispatched).Enqueue(24).Create() != 44 ||
            Trigger.On(EventKind.FactoryProductAbandoned).Enqueue(25).Create() != 44 ||
            Trigger.On(EventKind.EngineerRepaired).Enqueue(26).Create() != 44) return;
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
