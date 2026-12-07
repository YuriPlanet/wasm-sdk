using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.TriggerLab.Simulation.VarsModule;
using static Examples.TriggerLab.Simulation.EntryModule;

namespace Examples.TriggerLab.Simulation;

public sealed class Mod : RulesModule
{
    public override void OnInit()
    {
        VarsModule.Initialize();
        EntryModule.Initialize();
    }

    public override void OnScenarioStart()
    {
        var found = Query.Houses().Where(Prop.IsHuman, Op.Eq, 1).First();
        if (found == Refs.None) {
            Sim.Log("Trigger Lab: no human player");
            return;
        }
        human = found;
        Sim.Log("Trigger Lab: build tanks, fire a GI, fill a transport, save 5000, move your MCV...");
        // Birth: an immediate action and a module action on one trigger.
        var birth = Trigger.On(EventKind.Birth).Where(Prop.Owner, Op.Eq, human).Immediate(TriggerAction.Log("Trigger Lab: [Birth] a tank rolled out (immediate action)")).Enqueue(Dispatch.OnEvent(OnBirth));
        Report("Birth", BindAll(birth, TANKS));
        // Fire bound to a weapon, once.
        var m60 = Rules.Weapon(WeaponNames.M60);
        if (m60 != Refs.None) {
            Report("Fire", Made(Trigger.On(EventKind.Fire).Bind(m60).Once().Enqueue(Dispatch.OnEvent(OnFirstShot)).Create()));
        }
        else {
            Sim.Log("Trigger Lab: weapon M60 not found");
        }
        // PassengerAdded on transports.
        Report("PassengerAdded", BindAll(Trigger.On(EventKind.PassengerAdded).Enqueue(Dispatch.OnEvent(OnBoard)), TRANSPORTS));
        // PropertyPoll on the house's money, checked every 2 seconds.
        var rich = Trigger.OnProperty(Prop.Money, Op.Ge, RICH, 30).House(human).Enqueue(Dispatch.OnEvent(OnRich)).Create();
        if (rich != Refs.None) {
            richTrigger = rich;
        }
        else {
            Sim.Log("Trigger Lab: the PropertyPoll trigger was refused");
        }
        // HousePowerPoll with only an immediate action.
        Report("HousePowerPoll", Made(Trigger.OnHousePower(Op.Lt, 0, 30).House(human).Immediate(TriggerAction.Log("Trigger Lab: [HousePowerPoll] low power! Build a power plant.")).Create()));
        // VariablePoll on local 10.
        Report("VariablePoll", Made(Trigger.OnVariable(FLAG, Op.Eq, 1, 15).House(human).Enqueue(Dispatch.OnEvent(OnFlag)).Create()));
        // DistancePoll bound to one object: the starting MCV.
        var mcv = StartingMcv(human);
        if (mcv != Refs.None) {
            long cell = Sim.Get(mcv, Prop.Cell);
            if (Sim.LastStatus == Vera20k.Status.Ok) {
                Report("DistancePoll", Made(Trigger.OnDistance(cell, Op.Gt, 6 * Cell.LeptonsPerCell, 15).Bind(mcv).Once().Enqueue(Dispatch.OnEvent(OnMcvMoved)).Create()));
            }
        }
    }

    public override void OnFrame()
    {
        if (Sim.Frame() % 15 == 0)
        {
            var now = (long)Sim.Frame();
            if (pausedAt >= 0 && now - pausedAt >= 900) {
                if (TriggerRef.SetEnabled(richTrigger, true) == Vera20k.Status.Ok) {
                    Sim.Log("Trigger Lab: the money trigger is enabled again");
                }
                pausedAt = -1;
            }
            if (now > 0 && now % 900 == 0) {
                ArmyReport();
            }
        }
    }
}
