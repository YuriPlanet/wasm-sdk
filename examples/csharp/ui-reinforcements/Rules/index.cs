using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.UiReinforcements.Simulation.VarsModule;
using static Examples.UiReinforcements.Simulation.NotifyModule;

namespace Examples.UiReinforcements.Simulation;

internal static class EntryModule
{
    /** Message type 1: buy the reinforcements. The message is the one byte. */
    public static byte BUY = 1;

    public static int PRICE = 2000;

    public static int DROP_WAYPOINT = 3;

    public static void Initialize()
    {
    }
}
