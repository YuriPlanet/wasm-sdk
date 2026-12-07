using System;
using System.Collections.Generic;
using Vera20k;
using StateApi = Examples.MusterField.Simulation.StateModule;

using Examples.MusterField.Shared;

namespace Examples.MusterField.Simulation;

internal static class WorldModule
{
    public static int Clamp(int value, int lo, int hi)
    {
        return value < lo ? lo : value > hi ? hi : value;
    }

    public static long Offset(long cell, int dx, int dy)
    {
        var x = Clamp(Cell.X(cell) + dx, 1, 510);
        var y = Clamp(Cell.Y(cell) + dy, 1, 510);
        return Cell.At(x, y);
    }

    /** `to` minus `from` on the x axis. */
    public static int DeltaX(long from, long to)
    {
        return Cell.X(to) - Cell.X(from);
    }

    /** `to` minus `from` on the y axis. */
    public static int DeltaY(long from, long to)
    {
        return Cell.Y(to) - Cell.Y(from);
    }

    /** The cell `unit` stands on, or `NO_HANDLE`. */
    public static long CellOf(long unit)
    {
        var cell = Sim.Get(unit, Prop.Cell);
        return Sim.LastStatus == Vera20k.Status.Ok ? cell : Refs.None;
    }

    public static bool Alive(long unit)
    {
        if (unit == Refs.None) {
            return false;
        }
        var health = Sim.Get(unit, Prop.Health);
        return Sim.LastStatus == Vera20k.Status.Ok && health > 0;
    }

    /** Creates a unit on `spot` or the closest ring of cells that takes it; `NO_HANDLE` when none does. */
    public static long CreateNear(long spot, string id, long house)
    {
        var ty = Rules.TechnoType(id);
        if (ty == Refs.None) {
            return Refs.None;
        }
        for (var ring = 0; ring <= 5; ring++) {
            for (var dy = -ring; dy <= ring; dy++) {
                for (var dx = -ring; dx <= ring; dx++) {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != ring) {
                        continue;
                    }
                    var unit = Actions.CreateObject(Offset(spot, dx, dy), ty, house);
                    if (Sim.LastStatus == Vera20k.Status.Ok) {
                        return unit;
                    }
                }
            }
        }
        return Refs.None;
    }

    public static long[] FOUND = new long[64];

    /** Removes everything `house` has on the map, strays such as a tank's crew included. */
    public static void ClearForces(long house)
    {
        long after = 0;
        while (true) {
            var page = Query.Objects().OwnedBy(house).Page(FOUND, after);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                return;
            }
            var count = page.Count;
            var next = page.Next;
            for (var at = 0; at < count; at++) {
                Actions.Remove(FOUND[at]);
            }
            if (next == 0) {
                return;
            }
            after = next;
        }
    }

    public static long Credits()
    {
        var money = Sim.Get(StateApi.Player(), Prop.Money);
        return Sim.LastStatus == Vera20k.Status.Ok ? money : 0;
    }

    /** Pays the player; a negative amount charges them. */
    public static bool Pay(int amount)
    {
        return Actions.AddMoney(StateApi.Player(), amount) == Vera20k.Status.Ok;
    }

    /** What keeps a unit still and harmless: its speed modifier (`heldFire` the weapon one). */
    public static long heldSpeed = Refs.None;

    public static long heldFire = Refs.None;

    /** Holds `unit`; the two modifiers are `heldSpeed` and `heldFire` after. */
    public static void Hold(long unit)
    {
        var speed = Modifier.Multiply(unit, Prop.SpeedMultiplier, 0, -1);
        heldSpeed = Sim.LastStatus == Vera20k.Status.Ok ? speed : Refs.None;
        var fire = Modifier.OverrideWith(unit, Prop.DisableWeapons, 1, -1);
        heldFire = Sim.LastStatus == Vera20k.Status.Ok ? fire : Refs.None;
    }

    public static void Release(long speed, long fire)
    {
        if (speed != Refs.None) {
            Modifier.Remove(speed);
        }
        if (fire != Refs.None) {
            Modifier.Remove(fire);
        }
    }

    public static void Initialize()
    {
    }
}
