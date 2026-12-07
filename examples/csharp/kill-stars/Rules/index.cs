using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.KillStars.Simulation.VarsModule;

namespace Examples.KillStars.Simulation;

internal static class EntryModule
{
    public static long MAX_LEVEL = 10;

    public static long KILLS_PER_LEVEL = 2;

    public static void OnKill(EventRecord e)
    {
        var killer = e.Other;
        if (killer == Refs.None) {
            return;
        }
        var kills = Kills.Get(killer) + 1;
        Kills.Set(killer, kills);
        var level = kills / KILLS_PER_LEVEL;
        Level.Set(killer, level < MAX_LEVEL ? level : MAX_LEVEL);
    }

    public static void Initialize()
    {
    }
}
