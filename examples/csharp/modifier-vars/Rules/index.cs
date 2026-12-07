using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.ModifierVars.Simulation.VarsModule;

namespace Examples.ModifierVars.Simulation;

internal static class EntryModule
{
    /** The modified object and the modifier; 0 until set, and once expired. */
    public static long target = 0;

    public static long boost = 0;

    public static void Initialize()
    {
    }
}
