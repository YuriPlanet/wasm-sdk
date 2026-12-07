using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.IniShield.Simulation.EntryModule;

namespace Examples.IniShield.Simulation;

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
        EntryModule.Tick();
    }
}
