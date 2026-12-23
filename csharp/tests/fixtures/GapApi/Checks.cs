using Vera20k;
#if CLIENT
using Api = Vera20k.Client;
using Search = Vera20k.ClientQuerySearch;
#else
using Api = Vera20k.Sim;
using Search = Vera20k.QuerySearch;
#endif

internal static class Checks
{
    private static Search? found, absent, failed;
    private static int frame;
    private static readonly long Bridge = Cell.At(10, 10);
    private static void Assert(bool value, string message)
    {
        // Managed exceptions trap in finalized modules; the host retains the last assertion.
        if (!value) { Api.Log(message); throw new System.Exception(message); }
    }
    private static long[] Units(int count)
    {
        var units = new long[count];
        for (int i = 0; i < count; i++) units[i] = 1000 + i;
        return units;
    }
    private static Status Send(Order order)
    {
#if CLIENT
        return Client.SendOrder(order);
#else
        return Sim.Order(Refs.House(2), order);
#endif
    }
    private static long First(Query query)
    {
#if CLIENT
        return Client.FindFirst(query);
#else
        return query.First();
#endif
    }
    internal static void Register()
    {
#if CLIENT
        Assert(Client.RulesGet("General", "BuildSpeed") == "" && Client.LastStatus == Status.Unsupported, "rules in init");
        Assert(Client.BudgetLeft() == 123456 && Client.LastStatus == Status.Unsupported, "client budget in init");
#else
        Assert(Sim.BudgetLeft() == int.MaxValue, "sim budget in init");
        int key = Dispatch.OnEvent(record =>
        {
            Assert(record.Kind == EventKind.BridgeDestroyed && record.Cell == Bridge && record.Holder == Bridge,
                "bridge event fields");
            Assert(Cell.BridgeDeck(record.Cell) == 0, "collapsed bridge");
            Sim.Log("bridge event ok");
        });
        Assert(Trigger.On(EventKind.BridgeDestroyed).Bind(Bridge).Enqueue(key).Create() != 0, "bridge trigger");
#endif
    }
    internal static void Start()
    {
#if CLIENT
        Assert(Client.RulesGet("General", "BuildSpeed") == "0.75" && Client.LastStatus == Status.Ok, "merged rules");
        Assert(Client.RulesGet("General", "Missing") == "" && Client.LastStatus == Status.NotFound, "missing rule");
        Assert(Client.RulesGet("General", "Empty") == "" && Client.LastStatus == Status.Ok, "empty rule");
        Assert(Client.RulesGet("Units", "0") == "" && Client.LastStatus == Status.Refused, "hidden rule");
        string text = Client.RulesGet("界面", "说明");
        Assert(Client.LastStatus == Status.Ok && text == new string('矿', 400) + "!", "long UTF-8 rule");
        Assert(Client.RulesGet("General", "Retry") == "" && Client.LastStatus == Status.Refused, "refused retry");
        Assert(Client.OnBridge(101) && !Client.OnBridge(102), "client on bridge");
        Assert(!Client.OnBridge(103) && Client.LastStatus == Status.Gone, "hidden object status");
        Assert(Client.BridgeDeck(Bridge) == 1 && Client.BridgeDeck(Cell.At(11, 10)) == 2
            && Client.BridgeDeck(Cell.At(12, 10)) == 0, "client deck");
        Assert(Client.BridgeDeck(Cell.At(13, 10)) == 0 && Client.LastStatus == Status.Refused, "hidden cell status");
#else
        Assert(Techno.OnBridge(101) && !Techno.OnBridge(102), "sim on bridge");
        Assert(Cell.BridgeDeck(Bridge) == 1 && Cell.BridgeDeck(Cell.At(11, 10)) == 2
            && Cell.BridgeDeck(Cell.At(12, 10)) == 0, "sim deck");
#endif
        Assert(Api.Random(int.MinValue, int.MaxValue) == int.MaxValue && Api.LastStatus == Status.Ok, "wide random");
        Assert((int)Prop.OnBridge == 241 && (int)Prop.BridgeDeck == 242, "property wire IDs");
        Assert(Order.MaxUnits == 1024, "order max");
        foreach (int count in new[] { 64, 65, 1024 })
            Assert(Send(Order.Move(Bridge, Units(count))) == Status.Ok, "large order");
        Assert(Send(Order.Move(Bridge, Units(1025))) == Status.Refused, "oversize order");

        Command[] commands = { Command.Move, Command.MoveToObject, Command.Attack, Command.AttackMove,
            Command.Guard, Command.CaptureBuilding, Command.PlantC4, Command.ForceAttackCell, Command.Enter, Command.Harvest };
        foreach (var command in commands)
        {
            long target = command is Command.Move or Command.AttackMove or Command.Guard or Command.ForceAttackCell or Command.Harvest ? Bridge : 101;
#if CLIENT
            Assert(Send(Order.PlanWaypoint(command, target, 1000)) == Status.Unsupported, "client plan unsupported");
#else
            Assert(Send(Order.PlanWaypoint(command, target, 1000)) == Status.Ok, "plan waypoint");
#endif
        }
        Status planStatus =
#if CLIENT
            Status.Unsupported;
#else
            Status.Ok;
#endif
        Assert(Send(Order.PlanConnect(Bridge, 1000)) == planStatus && Send(Order.PlanConnect(101, 1000)) == planStatus
            && Send(Order.PlanCommit()) == planStatus, "plan connect/commit");
#if CLIENT
        Assert(Local.Select(Units(65), false) == Status.Ok && Local.Select(Units(1025), true) == Status.Ok, "large selection");
#else
        Assert(Sim.Order(Refs.House(9), Order.PlanCommit()) == Status.Unsupported, "host unsupported status");
        Assert(Sim.Order(Refs.House(10), Order.PlanCommit()) == Status.Refused, "host refused status");
#endif
        Assert(First(Query.Objects().OfType(Refs.Type(NameKind.TechnoType, 4))) == 888
            && Api.LastStatus == Status.Ok, "first immediate match");
        Assert(First(Query.Objects().OfType(Refs.Type(NameKind.TechnoType, 5))) == 0
            && Api.LastStatus == Status.Ok, "first exhausted");
        Assert(First(Query.Objects().OfType(Refs.Type(NameKind.TechnoType, 6))) == 0
            && Api.LastStatus == Status.Refused, "first host failure");
        var sparse = Query.Objects().OfType(Refs.Type(NameKind.TechnoType, 1)).Where(Prop.OnBridge, Op.Eq, 1);
#if CLIENT
        Assert(Client.FindFirst(sparse) == 0 && Api.LastStatus == Status.Refused, "bounded first");
        found = Client.SearchFirst(sparse);
        absent = Client.SearchFirst(Query.Cells().OfType(Refs.Type(NameKind.TechnoType, 2)).Where(Prop.BridgeDeck, Op.Eq, 2));
        failed = Client.SearchFirst(Query.Objects().OfType(Refs.Type(NameKind.TechnoType, 3)));
#else
        Assert(sparse.First() == 0 && Api.LastStatus == Status.Refused, "bounded first");
        found = sparse.SearchFirst();
        absent = Query.Cells().OfType(Refs.Type(NameKind.TechnoType, 2)).Where(Prop.BridgeDeck, Op.Eq, 2).SearchFirst();
        failed = Query.Objects().OfType(Refs.Type(NameKind.TechnoType, 3)).SearchFirst();
#endif
        // Changing the builder must not change the in-progress query snapshot.
        sparse.ClearFilters().OfType(Refs.Type(NameKind.TechnoType, 99));
        Api.Log("start checks ok");
    }
    internal static void Advance()
    {
        frame++;
        Assert(found != null && absent != null && failed != null, "search initialized");
        SearchState state = found!.Advance();
        Assert(state == (frame < 3 ? SearchState.Pending : SearchState.Found), "found state");
        Assert(found.Result == (frame < 3 ? 0 : 777) && found.LastStatus == Status.Ok, "found result");
        Assert(absent!.Advance() == (frame < 2 ? SearchState.Pending : SearchState.NotFound), "absent state");
        Assert(absent.Result == 0 && absent.LastStatus == Status.Ok, "absent result");
        Assert(failed!.Advance() == SearchState.Failed && failed.LastStatus == Status.Refused, "failed status");
        if (frame == 1) Assert(found.After == 10 && absent.After == 20, "empty page cursors");
        if (frame == 2) Assert(found.After == 30, "second cursor");
        // Terminal calls must not reach the host.
        if (frame >= 3) Assert(found.Advance() == SearchState.Found, "terminal idempotence");
        Api.Log("advance ok");
    }
}
