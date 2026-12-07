using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.IniAcademy.Simulation.EntryModule;

namespace Examples.IniAcademy.Simulation;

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
