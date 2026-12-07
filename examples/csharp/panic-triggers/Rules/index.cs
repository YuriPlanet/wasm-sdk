using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.PanicTriggers.Simulation;

internal static class EntryModule
{
    public static GlobalVar LOCAL_7 = Var.Local(7);

    public static long[] page = new long[64];

    public static void OnHit(EventRecord e)
    {
        LOCAL_7.Set(1);
        Sim.Log("panic-triggers: hit for " + e.Value.ToString());
    }

    public static void Initialize()
    {
        Dispatch.NamedAction("OnHit", OnHit);
    }
}
