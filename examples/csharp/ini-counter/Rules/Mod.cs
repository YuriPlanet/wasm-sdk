using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.IniCounter.Simulation.EntryModule;

namespace Examples.IniCounter.Simulation;

public sealed class Mod : RulesModule
{
    public override void OnInit()
    {
        EntryModule.Initialize();
    }

    public override void OnScenarioStart()
    {
        if ((int)rewardGranted == -1) {
            return;
        }
        if (Trigger.OnModuleEvent(rewardGranted).Enqueue(Dispatch.OnEvent(OnRewardGranted)).Create() == Refs.None) {
            Sim.Log("IniCounter: the Demo.RewardGranted listener could not be made");
        }
    }

    public override void OnFrame()
    {
        if (Sim.Frame() % 15 == 0)
        {
            EntryModule.Tick();
        }
    }
}
