using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.DecideFire.Simulation.EntryModule;

namespace Examples.DecideFire.Simulation;

public sealed class Mod : RulesModule
{
    public override void OnInit()
    {
        EntryModule.Initialize();
    }

    public override void OnScenarioStart()
    {
        var gi = Rules.TechnoType(UnitNames.GI);
        if (gi == Refs.None) {
            Sim.Log("decide-fire: no E1");
            return;
        }
        if (Trigger.On(EventKind.Fire).Bind(gi).Decide(Dispatch.OnDecision(DoubleShot)).Create() == Refs.None) {
            Sim.Log("decide-fire: the Fire trigger was refused");
        }
        if (Trigger.On(EventKind.FatalDamage).Bind(gi).Decide(Dispatch.OnDecision(QuietDeath)).Create() == Refs.None) {
            Sim.Log("decide-fire: the FatalDamage trigger was refused");
        }
    }

    public override void OnFrame()
    {
        if (Sim.Frame() % 300 == 0)
        {
            if (Sim.Frame() == 0) {
                return;
            }
            Sim.Log("decide-fire: doubled " + doubled.ToString() + " shots, " + refused.ToString() + " without room, " + deaths.ToString() + " quiet deaths");
        }
    }
}
