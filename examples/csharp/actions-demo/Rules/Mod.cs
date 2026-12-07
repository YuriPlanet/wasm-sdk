using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.ActionsDemo.Simulation.EntryModule;

namespace Examples.ActionsDemo.Simulation;

public sealed class Mod : RulesModule
{
    public override void OnInit()
    {
        EntryModule.Initialize();
    }

    public override void OnScenarioStart()
    {
        Report("actions-demo: kill", Actions.Kill(First(Category.Infantry), Refs.None));
        var id = Sim.Lookup(NameKind.Warhead, WarheadNames.Super);
        if ((int)id != -1) {
            var warhead = Types.Make(NameKind.Warhead, id);
            Report("actions-demo: damage", Actions.Damage(First(Category.Vehicle), 10, warhead));
        }
        var vehicle = First(Category.Vehicle);
        Report("actions-demo: heal", Actions.Heal(vehicle, 5));
        Report("actions-demo: guard", Techno.SetMission(vehicle, Mission.Guard));
        Report("actions-demo: set global", Actions.SetGlobal(3));
    }
}
