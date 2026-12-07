using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.UiReinforcements.Simulation.VarsModule;
using static Examples.UiReinforcements.Simulation.NotifyModule;
using static Examples.UiReinforcements.Simulation.EntryModule;

namespace Examples.UiReinforcements.Simulation;

public sealed class Mod : RulesModule
{
    public override void OnInit()
    {
        VarsModule.Initialize();
        NotifyModule.Initialize();
        EntryModule.Initialize();
    }

    public override void OnMessage(long sender, ReadOnlySpan<byte> data)
    {
        if (data.Length != 1 || data[0] != BUY) {
            return;
        }
        // Once per house, and only with the money.
        var bought = ReinforcementsBought.Get(sender);
        if (Sim.LastStatus != Vera20k.Status.Ok || bought != 0) {
            return;
        }
        var money = House.Money(sender);
        if (Sim.LastStatus != Vera20k.Status.Ok || money < PRICE) {
            return;
        }
        var htnk = Rules.TechnoType(UnitNames.RhinoTank);
        if (htnk == Refs.None) {
            return;
        }
        // An occupied cell refuses: charge only for a tank that exists.
        if (Actions.CreateObject(Waypoint.Number(DROP_WAYPOINT), htnk, sender) == Refs.None) {
            return;
        }
        Actions.AddMoney(sender, -PRICE);
        // Visible to the client module's next read.
        ReinforcementsBought.Set(sender, 1);
        Reinforced.Send(sender);
        Sim.Log("ui-reinforcements: reinforcements delivered");
    }
}
