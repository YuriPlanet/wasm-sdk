using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.PanicTriggers.Simulation.EntryModule;

namespace Examples.PanicTriggers.Simulation;

public sealed class Mod : RulesModule
{
    public override void OnInit()
    {
        EntryModule.Initialize();
    }

    public override void OnScenarioStart()
    {
        var trigger = Trigger.On(EventKind.TakeDamage).Enqueue(Dispatch.OnEvent(OnHit)).Create();
        if (trigger == Refs.None) {
            Sim.Log("panic-triggers: trigger_create failed");
            return;
        }
        var find = Query.Objects();
        long after = 0;
        while (true) {
            var found = find.Page(page, after);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                break;
            }
            var count = found.Count;
            var next = found.Next;
            for (var i = 0; i < count; i++) {
                TriggerRef.Bind(trigger, page[i]);
            }
            if (next == 0) {
                break;
            }
            after = next;
        }
    }
}
