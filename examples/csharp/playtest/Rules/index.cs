using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.Playtest.Simulation;

internal static class EntryModule
{
    /** The types whose hits are halved for human players. */
    public static string[] TOUGH = [UnitNames.GI, UnitNames.Conscript, UnitNames.GrizzlyTank, UnitNames.RhinoTank];

    public static long[] humans = new long[16];

    public static void Halve(ref DecideRecord d)
    {
        Decision.Set(ref d, d.Previous / 2);
    }

    public static void Initialize()
    {
    }
}
