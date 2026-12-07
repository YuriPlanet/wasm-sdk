using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.DecideDamage.Simulation;

internal static class EntryModule
{
    public static void Halve(ref DecideRecord d)
    {
        Decision.Set(ref d, d.Previous / 2);
    }

    public static List<string> lines = [];

    public static void Tally()
    {
        // Allocates every frame; keeps the last 30 strings.
        lines.Add("frame " + Sim.Frame().ToString());
        if (lines.Count > 30) {
            lines = lines.GetRange(lines.Count - 30, lines.Count - (lines.Count - 30));
        }
        if (Sim.Frame() % 900 == 0) {
            Sim.Log("decide-damage: " + lines[lines.Count - 1]);
        }
    }

    public static void Initialize()
    {
    }
}
