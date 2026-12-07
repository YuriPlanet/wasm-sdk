using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.MusterField.Shared.SharedLineModule;

using Examples.MusterField.Shared;

namespace Examples.MusterField.Simulation;

internal static class TextModule
{
    /** `line` in the players' message list. */
    public static void Say(Line line)
    {
        Sim.Log(line.Str);
    }

    public static void Initialize()
    {
    }
}
