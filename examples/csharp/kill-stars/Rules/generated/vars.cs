using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.KillStars.Simulation;

internal static class VarsModule
{
    public static ObjectVar Kills = new ObjectVar("Kills");

    public static ObjectVar Level = new ObjectVar("Level");

    public static void Initialize()
    {
    }
}
