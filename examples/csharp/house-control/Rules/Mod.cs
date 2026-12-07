using System;
using Vera20k;

namespace Examples.HouseControl.Rules;

public sealed class Mod : RulesModule
{
    private static readonly HouseVar state = new("HouseControl.State");
    private static readonly GlobalVar fastWorld = new("HouseControl.FastWorld");
    private static ulong granted;
    private static string buildSpeed = ".7";

    public override void OnScenarioStart()
    {
        long kirov = Vera20k.Rules.TechnoType(UnitNames.KirovAirship);
        if (kirov == Refs.None) { Sim.Log("house-control: no ZEP"); return; }
        long trigger = Trigger.On(EventKind.ProductionAllowed).Bind(kirov).Decide(Dispatch.OnDecision(Grant)).Create();
        if (trigger == Refs.None) Sim.Log("house-control: the grant trigger was refused");
        string loaded = Vera20k.Rules.Get(RulesSections.General, RulesKeys.BuildSpeed);
        if (loaded.Length > 0) buildSpeed = loaded;
    }

    private static void Grant(ref DecideRecord decision)
    {
        int index = (int)(decision.Event.House & ((1L << 47) - 1));
        if ((uint)index < 64 && (granted & (1UL << index)) != 0) Decision.Set(ref decision, 2);
    }

    public override void OnMessage(long sender, ReadOnlySpan<byte> data)
    {
        if (data.Length != 1) return;
        long current = state.Get(sender);
        long bit;
        switch (data[0])
        {
            case 1:
                bit = 1;
                Sim.Set(sender, Prop.InstantProduction, (current & bit) == 0 ? 63 : 0);
                break;
            case 2:
                bit = 2;
                Sim.Set(sender, Prop.IgnorePrerequisites, (current & bit) == 0 ? 1 : 0);
                break;
            case 3:
                bit = 4;
                if ((current & bit) == 0) Actions.Modify(sender, Prop.BuildTimeMultiplier, ModifierOp.Multiply, Refs.Fixed(0.25), -1, 7);
                else Actions.RemoveModifiers(sender, 7, Prop.BuildTimeMultiplier);
                break;
            case 4:
                bool enabled = fastWorld.Get() == 0;
                if (Vera20k.Rules.Set(RulesSections.General, RulesKeys.BuildSpeed, enabled ? "0.05" : buildSpeed) == Status.Ok) fastWorld.Set(enabled ? 1 : 0);
                else Sim.Log("house-control: BuildSpeed was refused");
                return;
            case 5:
                int index = (int)(sender & ((1L << 47) - 1));
                if ((uint)index >= 64) return;
                granted ^= 1UL << index;
                state.Set(sender, current ^ 8);
                return;
            default:
                return;
        }
        if (Sim.LastStatus == Status.Ok) state.Set(sender, current ^ bit);
        else Sim.Log("house-control: the toggle failed");
    }
}
