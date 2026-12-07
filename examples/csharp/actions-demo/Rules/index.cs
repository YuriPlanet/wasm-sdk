using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.ActionsDemo.Simulation;

internal static class EntryModule
{
    public static long First(Category category)
    {
        var prop = (Prop)Sim.Lookup(NameKind.Property, "Category");
        if ((int)prop == -1) {
            return Refs.None;
        }
        return Query.Objects().Where(prop, Op.Eq, (long)category).First();
    }

    public static void Report(string what, Status result)
    {
        Sim.Log(what);
        if (result != Vera20k.Status.Ok) {
            Sim.Log("actions-demo: failed");
        }
    }

    public static void Initialize()
    {
    }
}
