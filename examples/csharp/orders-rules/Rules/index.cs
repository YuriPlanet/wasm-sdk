using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.OrdersRules.Simulation;

internal static class EntryModule
{
    /** Whether the order went out. */
    public static bool ordered = false;

    public static long[] houses = new long[16];

    public static long[] unit = new long[1];

    public static void Tick()
    {
        if (ordered) {
            return;
        }
        // By name, as a module written for another engine version would.
        var isHuman = (Prop)Sim.Lookup(NameKind.Property, "IsHuman");
        var category = (Prop)Sim.Lookup(NameKind.Property, "Category");
        var cellProp = (Prop)Sim.Lookup(NameKind.Property, "Cell");
        if ((int)isHuman == -1 || (int)category == -1 || (int)cellProp == -1) {
            return;
        }
        var page = Query.Houses().Where(isHuman, Op.Eq, 0).Page(houses, 0);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        for (var i = 0; i < page.Count; i++) {
            long house = houses[i];
            var vehicle = Query.Objects().OwnedBy(house).Where(category, Op.Eq, (long)Category.Vehicle).First();
            if (vehicle == Refs.None) {
                continue;
            }
            long at = Sim.Get(vehicle, cellProp);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                continue;
            }
            unit[0] = vehicle;
            if (House.Order(house, Vera20k.Order.MoveTo(unit, Cell.At(Cell.X(at) + 2, Cell.Y(at)))) == Vera20k.Status.Ok) {
                Sim.Log("orders-rules: ordered");
                ordered = true;
                return;
            }
        }
    }

    public static void Initialize()
    {
    }
}
