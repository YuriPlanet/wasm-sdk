using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.MeteorStorm.Simulation;

internal static class EntryModule
{
    /** Seconds between storms. */
    public static int STORM_SECONDS = 45;

    /** Meteors per storm. */
    public static int METEORS = 3;

    /** Damage at the impact cell. */
    public static int DAMAGE = 120;

    /** Red Alert 2 global variable that counts the storms. */
    public static GlobalVar STORMS = Var.Global(20);

    /** Explosion animations to try, in order. */
    public static string[] ANIMS = [AnimationNames.Twlt070, AnimationNames.SmallBang48, AnimationNames.Fire01];

    public static long[] cells = new long[64];

    public static long[] caughtPage = new long[32];

    /** The mission timer shows the time to the next storm. */
    public static void RestartTimer()
    {
        Actions.TimerSet(STORM_SECONDS);
        Actions.TimerStart();
    }

    /** Ore cells after cell index `after`, written to `cells`; how many. */
    public static int OreCells(long after)
    {
        var page = Query.Cells().Where(Prop.Ore, Op.Gt, 0).Page(cells, after);
        return Sim.LastStatus == Vera20k.Status.Ok ? page.Count : 0;
    }

    /** `value` read through a call that may fail: 0 when it did. */
    public static long OrZero(long value)
    {
        return Sim.LastStatus == Vera20k.Status.Ok ? value : 0;
    }

    public static void OnStorm(EventRecord e)
    {
        var storm = STORMS.Get() + 1;
        STORMS.Set(storm);
        var warhead = Rules.Warhead(WarheadNames.HighExplosive);
        if (warhead == Refs.None) {
            Sim.Log("Meteor Storm: warhead HE not found");
            return;
        }
        var anim = -1;
        for (var i = 0; i < ANIMS.Length && (int)anim == -1; i++) {
            anim = Rules.Anim(ANIMS[i]);
        }
        // Up to 64 ore cells from a random place on the map; wrap to the start
        // when the random place is past the last ore cell.
        var count = OreCells((long)Sim.Random(0, 60000));
        if (count == 0) {
            count = OreCells(0);
        }
        if (count == 0) {
            Sim.Log("Meteor Storm: no ore left on the map - the sky stays clear");
            RestartTimer();
            return;
        }
        for (var m = 0; m < METEORS; m++) {
            long cell = cells[Sim.Random(0, count - 1)];
            var near = Query.Objects().Near(cell, 2).Page(caughtPage, 0);
            var caught = Sim.LastStatus == Vera20k.Status.Ok ? near.Count : 0;
            if ((int)anim != -1) {
                Actions.SpawnAnim(cell, anim);
            }
            Actions.DetonateWarhead(cell, warhead, DAMAGE);
            var ore = OrZero(Cell.Ore(cell));
            var height = OrZero(Cell.Height(cell));
            Sim.Log("Meteor Storm: impact at " + Cell.X(cell).ToString() + "," + Cell.Y(cell).ToString() + " (ore " + ore.ToString() + ", height " + height.ToString() + ") - " + caught.ToString() + " units in the blast");
        }
        if (storm % 4 == 0) {
            var active = Globals.IonStormActive();
            if (Sim.LastStatus == Vera20k.Status.Ok && !active && Actions.IonStormStart(450) == Vera20k.Status.Ok) {
                Sim.Log("Meteor Storm: a lightning storm follows the meteors!");
            }
        }
        RestartTimer();
        var timer = OrZero(Globals.MissionTimer());
        Sim.Log("Meteor Storm: storm " + storm.ToString() + " over; next in " + (timer / 15).ToString() + " s");
    }

    public static void Initialize()
    {
        Dispatch.NamedAction("OnStorm", OnStorm);
    }
}
