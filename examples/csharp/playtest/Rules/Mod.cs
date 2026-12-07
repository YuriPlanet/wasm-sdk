using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.Playtest.Simulation.EntryModule;

namespace Examples.Playtest.Simulation;

public sealed class Mod : RulesModule
{
    public override void OnInit()
    {
        EntryModule.Initialize();
    }

    public override void OnScenarioStart()
    {
        Sim.Log("Wasm test module: +1000 credits every 30 s for human players;");
        Sim.Log("their GIs, conscripts, Grizzlies and Rhinos take half damage.");
        var trigger = Trigger.On(EventKind.TakeDamage).WhereHouse(Prop.IsHuman, Op.Eq, 1);
        for (var i = 0; i < TOUGH.Length; i++) {
            var ty = Rules.TechnoType(TOUGH[i]);
            if (ty != Refs.None) {
                trigger.Bind(ty);
            }
        }
        // A failed binding is a refusal too, as the Rust SDK's `decide_sync` answers.
        if (trigger.Decide(Dispatch.OnDecision(Halve)).Create() == Refs.None || Sim.LastStatus != Vera20k.Status.Ok) {
            Sim.Log("Wasm test module: the half-damage trigger was refused");
        }
    }

    public override void OnFrame()
    {
        if (Sim.Frame() % 450 == 0)
        {
            var page = Query.Houses().Where(Prop.IsHuman, Op.Eq, 1).Page(humans, 0);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                return;
            }
            var count = page.Count;
            var paid = false;
            for (var i = 0; i < count; i++) {
                if (Actions.AddMoney(humans[i], 1000) == Vera20k.Status.Ok) {
                    paid = true;
                }
            }
            if (paid) {
                Sim.Log("Wasm test module: +1000 credits");
            }
        }
    }
}
