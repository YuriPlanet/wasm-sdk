using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.AiTakeover.Simulation.EntryModule;

namespace Examples.AiTakeover.Simulation;

public sealed class Mod : RulesModule
{
    public override void OnInit()
    {
        EntryModule.Initialize();
    }

    public override void OnScenarioStart()
    {
        EntryModule.Start();
    }

    public override void OnFrame()
    {
        if (Sim.Frame() % 15 == 0)
        {
            EntryModule.Tick();
        }
    }
}
