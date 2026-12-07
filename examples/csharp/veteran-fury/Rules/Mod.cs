using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.VeteranFury.Simulation.VarsModule;
using static Examples.VeteranFury.Simulation.EntryModule;

namespace Examples.VeteranFury.Simulation;

public sealed class Mod : RulesModule
{
    public override void OnInit()
    {
        VarsModule.Initialize();
        EntryModule.Initialize();
    }

    public override void OnScenarioStart()
    {
        Sim.Log("Veteran's Fury: +150 per kill; 3 kills make a veteran (x1.5 firepower).");
        Sim.Log("Tanks below 30% make a last stand; enemy waves every minute; 5% interest a minute.");
        var bounty = Trigger.On(EventKind.Killed).Enqueue(Dispatch.OnEvent(OnKill)).Create();
        if (bounty != Refs.None) {
            BindTypes(bounty, PREY);
        }
        else {
            Sim.Log("Veteran's Fury: the bounty trigger was refused");
        }
        var stand = Trigger.On(EventKind.TakeDamage).Where(Prop.HealthPercent, Op.Lt, 30).WhereHouse(Prop.IsHuman, Op.Eq, 1).Enqueue(Dispatch.OnEvent(OnLastStand)).Create();
        if (stand != Refs.None) {
            BindTypes(stand, TANKS);
        }
        else {
            Sim.Log("Veteran's Fury: the last-stand trigger was refused");
        }
    }

    public override void OnFrame()
    {
        if (Sim.Frame() % 900 == 0)
        {
            Interest();
            if (Sim.Frame() % WAVE_EVERY == 0) {
                Waves();
            }
        }
    }
}
