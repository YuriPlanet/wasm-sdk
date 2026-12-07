using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.MeteorStorm.Simulation.EntryModule;

namespace Examples.MeteorStorm.Simulation;

public sealed class Mod : RulesModule
{
    public override void OnInit()
    {
        EntryModule.Initialize();
    }

    public override void OnScenarioStart()
    {
        Sim.Log("Meteor Storm: every 45 s meteors strike the ore fields; the timer counts down.");
        Sim.Log("Every 4th storm brings lightning. Keep your harvesters moving!");
        if (Trigger.Every(STORM_SECONDS * 15).Enqueue(Dispatch.OnEvent(OnStorm)).Create() == Refs.None) {
            Sim.Log("Meteor Storm: the timer trigger was refused");
        }
        RestartTimer();
    }
}
