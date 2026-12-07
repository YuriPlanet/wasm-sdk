using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.ControlBench.Simulation;

internal static class BenchModule
{
    // ----------------------------------------------------------------- Areas
    public static int BASICS = 1;

    public static int TRIGGERS = 2;

    public static int COMBAT = 3;

    public static int MOVEMENT = 4;

    public static int FINALE = 5;

    // ----------------------------------------------------------------- Marks
    public static int MAX_MARKS = 1024;

    /** An open-addressed set of name hashes (0 is a free slot). */
    public static long[] MARKED = new long[MAX_MARKS];

    /** FNV-1a over the name's (ASCII) bytes, never 0. */
    public static long Hash(string name)
    {
        ulong h = 0xcbf29ce484222325;
        for (var i = 0; i < name.Length; i++) {
            h ^= (ulong)(name[i] & 0xff);
            h *= 0x100000001b3;
        }
        return (long)(h | 1);
    }

    public static int FirstSlot(long h)
    {
        return (int)((((ulong)h) >> 1) % (ulong)MAX_MARKS);
    }

    /** Adds `h` to the set; false when it was there already (or the set is full). */
    public static bool Insert(long h)
    {
        var first = FirstSlot(h);
        for (var step = 0; step < MAX_MARKS; step++) {
            var slot = (first + step) % MAX_MARKS;
            var v = unchecked(MARKED[slot]);
            if (v == 0) {
                MARKED[slot] = h;
                return true;
            }
            if (v == h) {
                return false;
            }
        }
        return false;
    }

    /** Whether hash `h` (`hash(name)`) is in the set. */
    public static bool Contains(long h)
    {
        var first = FirstSlot(h);
        for (var step = 0; step < MAX_MARKS; step++) {
            var v = unchecked(MARKED[(first + step) % MAX_MARKS]);
            if (v == 0) {
                return false;
            }
            if (v == h) {
                return true;
            }
        }
        return false;
    }

    /** Logs `DEMO-OK <name>` the first time `name` is marked. */
    public static void Mark(string name)
    {
        if (Insert(Hash(name))) {
            Sim.Log("DEMO-OK " + name);
        }
    }

    /** Whether `name` was marked. */
    public static bool Marked(string name)
    {
        return Contains(Hash(name));
    }

    /** Logs `BENCH-FAIL <name>: <why>` once per name. */
    public static void BenchFail(string name, string why)
    {
        if (Insert(Hash(name) ^ 0x5a5a)) {
            Sim.Log("BENCH-FAIL " + name + ": " + why);
        }
    }

    /** Marks `name` when `ok`, otherwise logs a bench failure. */
    public static void Check(string name, bool ok, string why)
    {
        if (ok) {
            Mark(name);
        }
        else {
            BenchFail(name, why);
        }
    }

    // ------------------------------------------------------- Result helpers
    // The Rust bench compares `Result`s (`get(x, p) == Ok(v)`); a TypeScript
    // read returns the value and leaves the status in `lastStatus()`.
    /** Whether the latest read answered `Ok`. */
    public static bool Ok()
    {
        return Sim.LastStatus == Vera20k.Status.Ok;
    }

    /**
     * Whether `Trigger.done()` (or `decideSync`) answered as the Rust `Ok`:
     * the Rust `done` fails on a failed binding, the TypeScript one returns
     * the trigger with `lastStatus()` the binding's status. Call it right
     * after `done`.
     */
    public static bool Made(long trigger)
    {
        return trigger != Refs.None && Sim.LastStatus == Vera20k.Status.Ok;
    }

    /** `get(reference, prop) == Ok(value)`. */
    public static bool Is(long reference, Prop prop, long value)
    {
        var v = Sim.Get(reference, prop);
        return Sim.LastStatus == Vera20k.Status.Ok && v == value;
    }

    /** `get(reference, prop) == Err(status)`. */
    public static bool Fails(long reference, Prop prop, Status status)
    {
        Sim.Get(reference, prop);
        return Sim.LastStatus == status;
    }

    /** `get(reference, prop).unwrap_or(otherwise)`. */
    public static long GetOr(long reference, Prop prop, long otherwise)
    {
        var v = Sim.Get(reference, prop);
        return Sim.LastStatus == Vera20k.Status.Ok ? v : otherwise;
    }

    /** Whether `out[..n]` holds `value`. */
    public static bool Holds(long[] @out, int n, long value)
    {
        for (var i = 0; i < n && i < @out.Length; i++) {
            if (unchecked(@out[i]) == value) {
                return true;
            }
        }
        return false;
    }

    /** A decimal number (`ini::int`'s use here: digits only, trimmed), −1 for other text. */
    public static long Parse(string text)
    {
        var s = text.Trim();
        if (s.Length == 0) {
            return -1;
        }
        long value = 0;
        for (var i = 0; i < s.Length; i++) {
            var c = (int)s[i];
            if (c < 48 || c > 57) {
                return -1;
            }
            value = value * 10 + (long)(c - 48);
        }
        return value;
    }

    // ----------------------------------------------------------------- Arena
    public static long playerHouse = Refs.None;

    public static long enemyHouse = Refs.None;

    public static long baseCell = Refs.None;

    /** The one human house. */
    public static long Player()
    {
        return playerHouse;
    }

    /** The first computer house. */
    public static long Enemy()
    {
        return enemyHouse;
    }

    /** The player's starting cell (their first object, the MCV). */
    public static long Base()
    {
        return baseCell;
    }

    public static int Clamp(int v, int lo, int hi)
    {
        return v < lo ? lo : v > hi ? hi : v;
    }

    public static long Offset(long cell, int dx, int dy)
    {
        return Cell.At(Clamp(Cell.X(cell) + dx, 1, 510), Clamp(Cell.Y(cell) + dy, 1, 510));
    }

    /** Each area's own corner of the map, a few cells out from the player's start. */
    public static long Arena(int area)
    {
        if (area == BASICS) {
            return Offset(Base(), -10, -10);
        }
        if (area == TRIGGERS) {
            return Offset(Base(), 10, -10);
        }
        if (area == COMBAT) {
            return Offset(Base(), -10, 10);
        }
        return Offset(Base(), 10, 10);
    }

    /** Creates a unit of type `id` for `house` on `spot` or the closest ring of cells that takes it; `NO_HANDLE` if none. */
    public static long Spawn(long spot, string id, long house)
    {
        var ty = Rules.TechnoType(id);
        if (ty == Refs.None) {
            return Refs.None;
        }
        for (var ring = 0; ring <= 6; ring++) {
            for (var dy = -ring; dy <= ring; dy++) {
                for (var dx = -ring; dx <= ring; dx++) {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != ring) {
                        continue;
                    }
                    var unit = Actions.CreateObject(Offset(spot, dx, dy), ty, house);
                    if (unit != Refs.None && Sim.LastStatus == Vera20k.Status.Ok) {
                        return unit;
                    }
                }
            }
        }
        return Refs.None;
    }

    public static bool Alive(long unit)
    {
        if (unit == Refs.None) {
            return false;
        }
        var health = Sim.Get(unit, Prop.Health);
        return Sim.LastStatus == Vera20k.Status.Ok && health > 0;
    }

    public static long[] HUMANS = new long[2];

    public static long[] COMPUTERS = new long[16];

    /** Finds the player, the opponent and the player's start; false without them. */
    public static bool FindSides()
    {
        var humans = Query.Houses().Where(Prop.IsHuman, Op.Eq, 1).Page(HUMANS, 0);
        if (Sim.LastStatus != Vera20k.Status.Ok || humans.Count != 1) {
            return false;
        }
        var human = HUMANS[0];
        var first = Query.Objects().OwnedBy(human).First();
        var cell = Sim.Get(first, Prop.Cell);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return false;
        }
        var page = Query.Houses().Where(Prop.IsHuman, Op.Eq, 0).Where(Prop.IsDefeated, Op.Eq, 0).Page(COMPUTERS, 0);
        var count = Sim.LastStatus == Vera20k.Status.Ok ? page.Count : 0;
        // The first computer house that owns something: the opponent, not a
        // neutral or special house.
        long foe = Refs.None;
        for (var i = 0; i < count; i++) {
            var h = COMPUTERS[i];
            if (Query.Objects().OwnedBy(h).First() != Refs.None) {
                foe = h;
                break;
            }
        }
        if (foe == Refs.None) {
            return false;
        }
        playerHouse = human;
        enemyHouse = foe;
        baseCell = cell;
        return true;
    }

    public static void Initialize() { }
}
