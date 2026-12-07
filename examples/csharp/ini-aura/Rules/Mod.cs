using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.IniAura.Simulation.VarsModule;
using static Examples.IniAura.Simulation.EntryModule;

namespace Examples.IniAura.Simulation;

public sealed class Mod : RulesModule
{
    public override void OnInit()
    {
        VarsModule.Initialize();
        EntryModule.Initialize();
    }

    public override void OnScenarioStart()
    {
        EntryModule.Start();
    }

    public override void OnFrame()
    {
        EntryModule.Tick();
    }
}
