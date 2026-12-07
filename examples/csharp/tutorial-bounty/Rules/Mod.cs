using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.TutorialBounty.Simulation.EntryModule;

namespace Examples.TutorialBounty.Simulation;

public sealed class Mod : RulesModule
{
    public override void OnInit()
    {
        EntryModule.Initialize();
    }

    public override void OnScenarioStart()
    {
        Sim.Log("Bounty: 200 credits for every GI or conscript killed.");
        // One trigger: the Killed event of every E1 (GI) and E2 (conscript).
        var trigger = Trigger.On(EventKind.Killed);
        List<string> names = [UnitNames.GI, UnitNames.Conscript];
        for (var i = 0; i < names.Count; i++) {
            var infantry = Rules.TechnoType(names[i]);
            if (infantry != Refs.None) {
                trigger.Bind(infantry);
            }
        }
        // When it fires, a record goes to `onKill` in the module phase.
        if (trigger.Enqueue(Dispatch.OnEvent(OnKill)).Create() == Refs.None) {
            Sim.Log("Bounty: the trigger was refused");
        }
    }
}
