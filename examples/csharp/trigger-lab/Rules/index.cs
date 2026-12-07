using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.TriggerLab.Simulation.VarsModule;

namespace Examples.TriggerLab.Simulation;

internal static class EntryModule
{
    public static string[] TANKS = [UnitNames.GrizzlyTank, UnitNames.RhinoTank, UnitNames.Ifv, UnitNames.ApocalypseTank, UnitNames.PrismTank, UnitNames.TankDestroyer, UnitNames.LasherTank, UnitNames.GattlingTank];

    public static string[] TRANSPORTS = [UnitNames.Ifv, UnitNames.BattleFortress, UnitNames.AlliedHoverTransport, UnitNames.SovietHoverTransport];

    public static string[] MCVS = [UnitNames.AlliedMcv, UnitNames.SovietMcv, UnitNames.YuriMcv];

    /** Red Alert 2 local variable 10: set when the player gets rich. */
    public static GlobalVar FLAG = Var.Local(10);

    public static long RICH = 5000;

    public static Prop[] HEALTH = [Prop.HealthPercent];

    public static long[] units = new long[64];

    /** The human player, the money trigger and the frame it was paused. */
    public static long human = 0;

    public static long richTrigger = 0;

    public static long pausedAt = -1;

    // ---------------------------------------------------------------- Handlers
    public static void OnBirth(EventRecord e)
    {
        var built = Built.Get(human) + 1;
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        if (Built.Set(human, built) == Vera20k.Status.Ok) {
            Sim.Log("Trigger Lab: [Birth] tanks built so far (house variable): " + built.ToString());
        }
    }

    public static void OnFirstShot(EventRecord e)
    {
        var target = e.Cell;
        Sim.Log("Trigger Lab: [Fire, once] the first GI shot of the match, at cell " + Cell.X(target).ToString() + "," + Cell.Y(target).ToString());
    }

    public static void OnBoard(EventRecord e)
    {
        Sim.Log("Trigger Lab: [PassengerAdded] a soldier boarded; space left: " + e.Value.ToString());
    }

    public static void OnRich(EventRecord e)
    {
        Sim.Log("Trigger Lab: [PropertyPoll] money reached " + e.Value.ToString() + " - setting local 10");
        FLAG.Set(1);
    }

    public static void OnFlag(EventRecord e)
    {
        Sim.Log("Trigger Lab: [VariablePoll] local 10 is set; pausing the money trigger for a minute");
        FLAG.Set(0);
        if (TriggerRef.SetEnabled(richTrigger, false) == Vera20k.Status.Ok) {
            pausedAt = (long)Sim.Frame();
        }
    }

    public static void OnMcvMoved(EventRecord e)
    {
        Sim.Log("Trigger Lab: [DistancePoll, once] your MCV is 6 cells from where it started");
    }

    // ------------------------------------------------------------------ Start
    /** Makes `trigger` and binds it to each of `names` the rules know. */
    public static bool BindAll(Trigger trigger, string[] names)
    {
        var made = trigger.Create();
        if (made == Refs.None) {
            return false;
        }
        for (var i = 0; i < names.Length; i++) {
            var ty = Rules.TechnoType(names[i]);
            if (ty != Refs.None) {
                TriggerRef.Bind(made, ty);
            }
        }
        return true;
    }

    /**
     * Whether `done` made `trigger` and bound it: the Rust SDK's `done` answers
     * an error for a failed binding too.
     */
    public static bool Made(long trigger)
    {
        return trigger != Refs.None && Sim.LastStatus == Vera20k.Status.Ok;
    }

    public static void Report(string what, bool ok)
    {
        if (!ok) {
            Sim.Log("Trigger Lab: the " + what + " trigger was refused");
        }
    }

    public static long StartingMcv(long house)
    {
        for (var i = 0; i < MCVS.Length; i++) {
            var ty = Rules.TechnoType(MCVS[i]);
            if (ty == Refs.None) {
                continue;
            }
            var mcv = Query.Objects().OwnedBy(house).OfType(ty).First();
            if (mcv != Refs.None) {
                return mcv;
            }
        }
        return Refs.None;
    }

    // ----------------------------------------------------------- Every second
    /** The human player's units and their average health, read in one call. */
    public static void ArmyReport()
    {
        var page = Query.Objects().OwnedBy(human).Where(Prop.Category, Op.Ne, (long)Category.Building).Page(units, 0);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        var count = page.Count;
        if (count == 0) {
            return;
        }
        var list = new long[count];
        for (var i = 0; i < count; i++) {
            list[i] = units[i];
        }
        var health = new long[count];
        Sim.GetMany(list, HEALTH, health);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        long total = 0;
        for (var i = 0; i < count; i++) {
            total += health[i];
        }
        Sim.Log("Trigger Lab: [get_many] army report - " + count.ToString() + (count == units.Length ? "+ units" : " units") + ", average health " + (total / (long)count).ToString() + "%");
    }

    public static void Initialize()
    {
        Dispatch.NamedAction("OnBirth", OnBirth);
        Dispatch.NamedAction("OnFirstShot", OnFirstShot);
        Dispatch.NamedAction("OnBoard", OnBoard);
        Dispatch.NamedAction("OnRich", OnRich);
        Dispatch.NamedAction("OnFlag", OnFlag);
        Dispatch.NamedAction("OnMcvMoved", OnMcvMoved);
    }
}
