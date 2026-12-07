using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.DecideDamage.Simulation.EntryModule;

namespace Examples.DecideDamage.Simulation;

public sealed class Mod : RulesModule
{
    public override void OnInit()
    {
        EntryModule.Initialize();
    }

    public override void OnScenarioStart()
    {
        var trigger = Trigger.On(EventKind.TakeDamage).Decide(Dispatch.OnDecision(Halve)).Create();
        if (trigger == Refs.None) {
            Sim.Log("decide-damage: trigger_create failed");
            return;
        }
        var find = Query.Objects();
        var page = new long[64];
        long after = 0;
        do {
            var result = find.Page(page, after);
            for (var i = 0; i < result.Count; i++) {
                TriggerRef.Bind(trigger, page[i]);
            }
            after = result.Next;
        } while (after != 0);
    }

    public override void OnFrame()
    {
        EntryModule.Tally();
    }
}
