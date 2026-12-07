using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.DecideFire.Simulation;

internal static class EntryModule
{
    public static int doubled = 0;

    public static int refused = 0;

    public static int deaths = 0;

    public static void DoubleShot(ref DecideRecord d)
    {
        // The native shot (or the previous module's first entry).
        var first = Decision.PreviousProjectile(ref d, 0);
        var second = Decision.Projectile(ref d, 1);
        if (!first.IsValid || !second.IsValid) {
            refused++;
            return;
        }
        second.CopyFrom(first);
        if (Decision.SetProjectileCount(ref d, 2)) {
            doubled++;
        }
    }

    public static void QuietDeath(ref DecideRecord d)
    {
        var plan = Decision.WithFlags(ref d, FatalDamageDecision.ANNOUNCE, false);
        plan |= FatalDamageDecision.DEBRIS;
        Decision.Set(ref d, plan);
        deaths++;
    }

    public static void Initialize()
    {
    }
}
