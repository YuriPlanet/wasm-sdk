using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.ModifierVars.Simulation;

internal static class VarsModule
{
    public static GlobalVar Wave = new GlobalVar("Wave");

    public static ObjectVar Marked = new ObjectVar("Marked");

    public static void Initialize()
    {
    }
}
