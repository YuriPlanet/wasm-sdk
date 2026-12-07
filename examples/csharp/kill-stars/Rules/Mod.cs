using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.KillStars.Simulation.VarsModule;
using static Examples.KillStars.Simulation.EntryModule;

namespace Examples.KillStars.Simulation;

public sealed class Mod : RulesModule
{
    public override void OnInit()
    {
        VarsModule.Initialize();
        EntryModule.Initialize();
    }

    public override void OnScenarioStart()
    {
        var trigger = Trigger.On(EventKind.Killed);
        List<string> victims = [UnitNames.GI, UnitNames.Conscript, UnitNames.GuardianGI, UnitNames.GrizzlyTank, UnitNames.RhinoTank, UnitNames.Ifv, UnitNames.FlakTrack, UnitNames.SovietAttackDog, UnitNames.AlliedAttackDog];
        for (var i = 0; i < victims.Count; i++) {
            var kind = Rules.TechnoType(victims[i]);
            if (kind != Refs.None) {
                trigger.Bind(kind);
            }
        }
        if (trigger.Enqueue(Dispatch.OnEvent(OnKill)).Create() == Refs.None) {
            Sim.Log("kill-stars: the trigger was refused");
        }
    }
}
