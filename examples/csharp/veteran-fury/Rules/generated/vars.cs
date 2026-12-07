using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.VeteranFury.Simulation;

internal static class VarsModule
{
    public static GlobalVar Wave = new GlobalVar("Wave");

    public static ObjectVar Kills = new ObjectVar("Kills");

    public static ObjectVar Rallied = new ObjectVar("Rallied");

    public static void Initialize()
    {
    }
}
