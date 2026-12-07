using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.ControlBench.Simulation.BenchModule;
using BasicsApi = Examples.ControlBench.Simulation.BasicsModule;
using TriggersApi = Examples.ControlBench.Simulation.TriggersModule;
using CombatApi = Examples.ControlBench.Simulation.CombatModule;
using MovementApi = Examples.ControlBench.Simulation.MovementModule;
using static Examples.ControlBench.Simulation.FinaleModule;
using static Examples.ControlBench.Simulation.EntryModule;

namespace Examples.ControlBench.Simulation;

public sealed class Mod : RulesModule
{
    public override void OnInit()
    {
        BenchModule.Initialize();
        FinaleModule.Initialize();
        VarsModule.Initialize();
        BasicsModule.Initialize();
        StateModule.Initialize();
        RecordsModule.Initialize();
        SetupModule.Initialize();
        StepsModule.Initialize();
        TeamsModule.Initialize();
        TriggersModule.Initialize();
        CombatModule.Initialize();
        MovementModule.Initialize();
        EntryModule.Initialize();
    }

    public override void OnRules()
    {
        EntryModule.RulesStage();
    }

    public override void OnScenarioStart()
    {
        BasicsApi.Start();
        TriggersApi.Start();
        CombatApi.Start();
        MovementApi.Start();
    }

    public override void OnFrame()
    {
        EntryModule.Tick();
    }
}
