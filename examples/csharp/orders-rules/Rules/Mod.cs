using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.OrdersRules.Simulation.EntryModule;

namespace Examples.OrdersRules.Simulation;

public sealed class Mod : RulesModule
{
    public override void OnInit()
    {
        EntryModule.Initialize();
    }

    public override void OnRules()
    {
        var strength = Ini.Int(Rules.Get(UnitNames.GI, RulesKeys.Strength), 125);
        if (Rules.Set(UnitNames.GI, RulesKeys.Strength, (strength * 2).ToString()) == Vera20k.Status.Ok) {
            Sim.Log("orders-rules: doubled E1 Strength");
        }
    }

    public override void OnFrame()
    {
        EntryModule.Tick();
    }
}
