using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.ControlBench.Simulation.BenchModule;

namespace Examples.ControlBench.Simulation;

internal static class StateModule
{
    public static int OPENED = 0;

    public static int ARENA = 1;

    // Type references (0: not in the rules).
    public static int WEAPON_105 = 2;

    public static int WARHEAD_AP = 3;

    public static int PROJECTILE_CANNON = 4;

    /** The `PIFF` animation's ID plus one. */
    public static int ANIM = 5;

    public static int SUPER = 6;

    public static int TYPE_FV = 7;

    public static int TYPE_HTNK = 8;

    public static int TYPE_E1 = 9;

    public static int TYPE_E2 = 10;

    public static int TYPE_ENGINEER = 11;

    // Units.
    public static int SHOOTER = 12;

    public static int VICTIM = 13;

    public static int DUMMY = 14;

    public static int FOOT = 15;

    public static int KILLED = 16;

    public static int MOVER = 17;

    public static int CONVERTED = 18;

    public static int IFV = 19;

    public static int RIDER = 20;

    public static int SWITCHED = 21;

    public static int BAIT = 22;

    public static int ORDERED_1 = 23;

    public static int ORDERED_2 = 24;

    public static int YURI = 25;

    public static int CONTROLLED = 26;

    public static int MIRAGE = 27;

    public static int DOG = 28;

    // Triggers.
    public static int TR_TIMER = 29;

    public static int TR_WEAPON = 30;

    public static int TR_WARHEAD = 31;

    public static int TR_PROJECTILE = 32;

    public static int TR_UNBIND = 33;

    public static int TR_HOUSE_NO = 34;

    public static int TR_SET_VAR = 35;

    public static int TR_TRANSFERRED = 36;

    // Readings and progress.
    public static int PING_HEALTH = 37;

    public static int PING_MONEY = 38;

    public static int MODIFIER = 39;

    public static int CELL_ROW = 40;

    public static int CELL_COLUMN = 41;

    public static int MOVER_START = 42;

    public static int CLAIMED = 43;

    public static int SUPER_GRANTED = 44;

    public static int SUBJECT_YES = 45;

    public static int SUBJECT_NO = 46;

    public static int OTHER_YES = 47;

    public static int OTHER_NO = 48;

    public static int HOUSE_YES = 49;

    public static int HOUSE_NO = 50;

    public static int UNBIND_YES = 51;

    public static int UNBIND_NO = 52;

    /** The unit `Remove` took, checked on a later frame. */
    public static int REMOVED = 53;

    // TeamTypes (type references) and the types their `Birth` is bound to.
    public static int TEAM = 54;

    public static int CHRONO_TEAM = 55;

    public static int TYPE_TNKD = 56;

    public static int TYPE_SNIPE = 57;

    public static int TYPE_GAP = 58;

    /** Which reinforcement the next Tank Destroyer's `Birth` belongs to. */
    public static int TEAM_PHASE = 59;

    /** The module events this area registers (the Rust `EventSlot`s): −1 until registered. */
    public static int PING = 60;

    public static int PONG = 61;

    public static int GLOBAL_EVENT = 62;

    public static int SLOTS = 63;

    public static long[] STATE = new long[SLOTS];

    public static long Ld(int slot)
    {
        return unchecked(STATE[slot]);
    }

    public static void St(int slot, long value)
    {
        STATE[slot] = value;
    }

    /** The cell `dx`, `dy` from the arena's corner. */
    public static long At(int dx, int dy)
    {
        return Offset(Ld(ARENA), dx, dy);
    }

    public static long Unit(int slot)
    {
        return Ld(slot);
    }

    public static bool Have(int slot)
    {
        return Ld(slot) != Refs.None;
    }

    /** An event slot's ID (−1 for none). */
    public static int EventId(int slot)
    {
        return (int)Ld(slot);
    }

    /** A unit's health, −1 once it is gone. */
    public static long Health(long t)
    {
        var v = Sim.Get(t, Prop.Health);
        return Sim.LastStatus == Vera20k.Status.Ok ? v : -1;
    }

    /** The player's money, −1 when it cannot be read. */
    public static long Money()
    {
        var v = Sim.Get(Player(), Prop.Money);
        return Sim.LastStatus == Vera20k.Status.Ok ? v : -1;
    }

    /** Removes one of this area's units once its part is done. */
    public static void Retire(int slot)
    {
        if (Have(slot) && Alive(Unit(slot))) {
            Actions.Remove(Unit(slot));
        }
    }

    public static void Initialize()
    {
        STATE[PING] = -1;
        STATE[PONG] = -1;
        STATE[GLOBAL_EVENT] = -1;
    }
}
