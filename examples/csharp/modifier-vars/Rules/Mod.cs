using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.ModifierVars.Simulation.VarsModule;
using static Examples.ModifierVars.Simulation.EntryModule;

namespace Examples.ModifierVars.Simulation;

public sealed class Mod : RulesModule
{
    public override void OnInit()
    {
        VarsModule.Initialize();
        EntryModule.Initialize();
    }

    public override void OnScenarioStart()
    {
        var first = Query.Objects().First();
        var made = Modifier.Multiply(first, Prop.FirepowerMultiplier, Refs.Fixed(2.0), 30);
        if (made == Refs.None) {
            Sim.Log("modifier-vars: modify failed");
            return;
        }
        target = first;
        boost = made;
        var power = Sim.Get(first, Prop.FirepowerMultiplier);
        if (Sim.LastStatus == Vera20k.Status.Ok && power == 2 * Refs.FixedOne) {
            Sim.Log("modifier-vars: doubled");
        }
        var marked = Marked.Set(first, 1) == Vera20k.Status.Ok;
        var wave = Wave.Get();
        var raised = Sim.LastStatus == Vera20k.Status.Ok && Wave.Set(wave + 1) == Vera20k.Status.Ok;
        if (marked && raised) {
            Sim.Log("modifier-vars: variables set");
        }
    }

    public override void OnFrame()
    {
        if (Sim.Frame() % 1 == 0)
        {
            if (boost == 0) {
                return;
            }
            Sim.Get(boost, Prop.Remaining);
            if (Sim.LastStatus != Vera20k.Status.Gone) {
                return;
            }
            var power = Sim.Get(target, Prop.FirepowerMultiplier);
            if (Sim.LastStatus == Vera20k.Status.Ok && power == Refs.FixedOne) {
                Sim.Log("modifier-vars: expired");
                boost = 0;
            }
        }
    }
}
