using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.SiegeDoctrine.Simulation.EntryModule;

namespace Examples.SiegeDoctrine.Simulation;

public sealed class Mod : RulesModule
{
    public override void OnInit()
    {
        EntryModule.Initialize();
    }

    public override void OnRules()
    {
        var doubled = 0;
        for (var i = 0; i < DEFENSES.Length; i++) {
            var section = DEFENSES[i];
            var strength = Ini.Int(Rules.Get(section, RulesKeys.Strength));
            // As Rust's `parse::<i32>()`: a decimal that fits an i32.
            if (Sim.LastStatus != Vera20k.Status.Ok || strength < int.MinValue || strength > int.MaxValue) {
                continue;
            }
            if (Rules.Set(section, RulesKeys.Strength, ((int)strength * 2).ToString()) == Vera20k.Status.Ok) {
                doubled++;
            }
        }
        if (doubled == 0) {
            Sim.Log("Siege Doctrine: no defense found to strengthen");
        }
    }

    public override void OnScenarioStart()
    {
        Sim.Log("Siege Doctrine: base defenses have double strength.");
        Sim.Log("Engineers can't capture before 3:00, heavy tanks unlock at 5:00, superweapons at 10:00.");
        Decide(EventKind.ProductionAllowed, HEAVY, HeavyTanks, "heavy tanks");
        Decide(EventKind.ProductionQueued, SUPERWEAPON_BUILDINGS, Superweapons, "superweapons");
        Decide(EventKind.CommandAllowed, ENGINEER_TYPES, Engineers, "engineers");
        if (Trigger.On(EventKind.Defeat).Decide(Dispatch.OnDecision(LastChance)).Create() == Refs.None) {
            Sim.Log("Siege Doctrine: the defeat trigger was refused");
        }
    }

    public override void OnFrame()
    {
        if (Sim.Frame() % 15 == 0)
        {
            var now = Sim.Frame();
            var next = 0;
            var at = 0;
            var text = "";
            if (announced == 0) {
                next = 1;
                at = ENGINEER_UNLOCK;
                text = "Siege Doctrine: 3:00 - engineers may capture buildings now.";
            }
            else {
                if (announced == 1) {
                    next = 2;
                    at = HEAVY_UNLOCK;
                    text = "Siege Doctrine: 5:00 - heavy tanks are on the sidebar.";
                }
                else {
                    if (announced == 2) {
                        next = 3;
                        at = SUPERWEAPON_UNLOCK;
                        text = "Siege Doctrine: 10:00 - superweapons can be built.";
                    }
                    else {
                        return;
                    }
                }
            }
            if (now >= at) {
                Sim.Log(text);
                announced = next;
            }
        }
    }
}
