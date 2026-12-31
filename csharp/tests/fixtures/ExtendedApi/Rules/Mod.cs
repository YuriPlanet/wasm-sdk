using System;
using Vera20k;

public sealed class Mod : RulesModule
{
    private static bool CheckOrders()
    {
        long[] actors = [55];
        long cell = Refs.Cell(3, 4);
        long type = Refs.Type(NameKind.TechnoType, 42);
        Order[] orders =
        [
            Order.UndeployBuilding(actors), Order.SuspendProduction(type), Order.ToggleRepair(actors),
            Order.UnloadPassengers(actors), Order.CaptureBuilding(actors, 88), Order.PlantC4(actors, 88),
            Order.ToggleInfantryDeploy(actors), Order.ForceAttackCell(actors, cell), Order.SellWallAtCell(cell),
            Order.Scatter(actors), Order.TogglePrimaryFactory(actors), Order.Enter(actors, 88), Order.Harvest(actors, cell)
        ];
        foreach (var order in orders)
            if (Sim.Order(Refs.House(2), order) != Status.Ok) return false;
        return true;
    }

    private static bool Rejected(Trigger trigger) => trigger.Create() == 0 && Sim.LastStatus == Status.Refused;

    private static bool CheckActions()
    {
        long cell = Refs.Cell(3, 4);
        long house = Refs.House(2);
        return Actions.NukeStrike(cell) == Status.Refused &&
            Actions.ShowText("目标 A") == Status.Ok &&
            Actions.TimerSet(37) == Status.Ok &&
            Actions.SuperWeaponReset(house, Refs.Type(NameKind.SuperWeapon, 4)) == Status.Ok &&
            Actions.Damage(55, 90, Refs.Type(NameKind.Warhead, 7), 88) == Status.Ok &&
            Actions.CreateObject(cell, Refs.Type(NameKind.TechnoType, 42), house) == 4294967301L;
    }

    private static bool CheckTriggerLimits()
    {
        var events = Trigger.On(EventKind.Timer).Enqueue(1);
        var clauses = Trigger.On(EventKind.Timer).Enqueue(1);
        var actions = Trigger.On(EventKind.Timer);
        for (int i = 0; i < 17; i++)
        {
            if (i != 0) events.And(EventKind.Timer);
            clauses.Where(Prop.Owner, Op.Eq, 0);
        }
        for (int i = 0; i < 33; i++) actions.Enqueue(1);
        return Rejected(events) && Rejected(clauses) && Rejected(actions) &&
            Rejected(Trigger.On(EventKind.Timer)) &&
            Rejected(Trigger.On(EventKind.Timer).Do(ActionKind.Log, Target.Subject, default, new string('界', 342)));
    }

    public override void OnFrame()
    {
        if (Techno.ActiveWeapon(6) != -1 || Techno.OccupiedReach(6) != 9 || House.BotStatus(5) != BotStatus.Playing || House.BotFrameOps(5) != 456 ||
            Techno.TurretIdleFacing(6) != -1 || Techno.TurretTurnLimit(6) != 100) return;
        Span<byte> query = stackalloc byte[64];
        if (Query.Projectiles().Encode(query) != 64 || query[0] != 9) return;
        if (!CheckOrders() || !CheckTriggerLimits()) return;
        if (Sim.Action(ActionKind.CreateProjectile, 55) != 0 || Sim.LastStatus != Status.Refused) return;
        if (Actions.AttachRoutine(55, RoutineKind.Kite, radiusCells: 65) != Status.Refused) return;
        Actions.AttachRoutine(55, RoutineKind.SpyApproach, -1, 2, 32, 500, Refs.Cell(3, 4), 9);
        Actions.DetachRoutine(55);
        var spec = new ProjectileSpec { ProjectileType = 7, Weapon = -1, Target = 99, Data0 = 123, Z = -17 };
        if (Actions.CreateProjectile(55, spec, 15, 8) != 700) return;
        Actions.DetonateProjectile(700);
        Actions.RemoveProjectile(701);
        Actions.SuperWeaponSetRecharge(5, Refs.Type(NameKind.SuperWeapon, 4), 66);
        Actions.SetDefensiveTargetCell(5, Refs.Cell(3, 4));
        Actions.SetGroup(55, 8);
        if (!CheckActions()) return;
        Sim.Log("rules ok");
    }

    public override void OnDecide(Span<DecideRecord> decisions)
    {
        ref var d = ref decisions[0];
        if (d.Event.Kind == EventKind.MissionStep)
        {
            var step = Decision.NewMissionStep(ref d);
            if (step.IsValid && step.Mission == MissionStepResult.NoMission) step.Delay = 2;
            return;
        }
        if (!Decision.SetPath(ref d, PathKind.Waypoints, 1, 0, 0, []) && d.Handled == 0)
            Decision.SetPathTo(ref d, PathKind.Waypoints, 1, 0, 0, 11, 12, 13);
    }
}
