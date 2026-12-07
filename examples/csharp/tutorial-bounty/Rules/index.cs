using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.TutorialBounty.Simulation;

internal static class EntryModule
{
    /** One kill: pay the killer's owner. */
    public static void OnKill(EventRecord e)
    {
        // The killer may be gone already (it died in the same frame).
        var house = Techno.Owner(e.Other);
        if (house == Refs.None) {
            return;
        }
        if (Actions.AddMoney(house, 200) == Vera20k.Status.Ok) {
            Sim.Log("Bounty: +200 credits");
        }
    }

    public static void Initialize()
    {
        // INI triggers can call it as `Wasm:OnKill`.
        Dispatch.NamedAction("OnKill", OnKill);
    }
}
