using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.SiegeDoctrine.Simulation;

internal static class EntryModule
{
    public static int MINUTE = 900;

    public static int HEAVY_UNLOCK = 5 * MINUTE;

    public static int SUPERWEAPON_UNLOCK = 10 * MINUTE;

    public static int ENGINEER_UNLOCK = 3 * MINUTE;

    public static long LAST_CHANCE_CREDITS = 3000;

    public static string[] DEFENSES = [BuildingNames.Pillbox, BuildingNames.SentryGun, BuildingNames.PrismTower, BuildingNames.TeslaCoil, BuildingNames.FlakCannon];

    public static string[] HEAVY = [UnitNames.ApocalypseTank, UnitNames.PrismTank, UnitNames.TankDestroyer];

    public static string[] SUPERWEAPON_BUILDINGS = [BuildingNames.WeatherControlDevice, BuildingNames.NuclearMissileSilo, BuildingNames.Chronosphere, BuildingNames.IronCurtain, BuildingNames.PsychicDominator, BuildingNames.GeneticMutator];

    public static string[] ENGINEER_TYPES = [UnitNames.AlliedEngineer, UnitNames.SovietEngineer, UnitNames.YuriEngineer];

    /** Bindings one trigger builder holds; more are bound after it is made. */
    public static int BUILDER_BINDS = 8;

    public static long[] late = new long[BUILDER_BINDS];

    /** The last unlock announced: 0 none, then 1, 2 and 3. */
    public static int announced = 0;

    // --------------------------------------------------------------- Decisions
    public static void HeavyTanks(ref DecideRecord d)
    {
        if (Sim.Frame() < HEAVY_UNLOCK) {
            Decision.Set(ref d, 0);
        }
    }

    public static void Superweapons(ref DecideRecord d)
    {
        if (Sim.Frame() < SUPERWEAPON_UNLOCK) {
            Decision.Set(ref d, 0);
        }
    }

    public static void Engineers(ref DecideRecord d)
    {
        if (Sim.Frame() < ENGINEER_UNLOCK && d.Event.Other != Refs.None) {
            Decision.Set(ref d, 0);
        }
    }

    public static void LastChance(ref DecideRecord d)
    {
        var house = d.Event.House;
        var isHuman = Sim.Get(house, Prop.IsHuman);
        var human = Sim.LastStatus == Vera20k.Status.Ok && isHuman == 1;
        var money = Sim.Get(house, Prop.Money);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            money = 0;
        }
        if (human && money >= LAST_CHANCE_CREDITS) {
            Decision.Set(ref d, 0);
        }
    }

    // ------------------------------------------------------------------ Start
    /**
     * A decision trigger on `event` bound to each type of `names`; a trigger
     * builder holds 8 bindings, more are bound after it is made.
     */
    public static void Decide(EventKind @event, string[] names, DecisionHandler fn, string what)
    {
        var trigger = Trigger.On(@event);
        var lateLen = 0;
        for (var i = 0; i < names.Length; i++) {
            var ty = Rules.TechnoType(names[i]);
            if (ty == Refs.None) {
                continue;
            }
            if (i < BUILDER_BINDS) {
                trigger.Bind(ty);
            }
            else {
                if (lateLen < late.Length) {
                    late[lateLen++] = ty;
                }
            }
        }
        var made = trigger.Decide(Dispatch.OnDecision(fn)).Create();
        // A failed binding is a refusal too, as the Rust SDK's `decide_sync` answers.
        if (made == Refs.None || Sim.LastStatus != Vera20k.Status.Ok) {
            Sim.Log("Siege Doctrine: the trigger for " + what + " was refused");
            return;
        }
        for (var i = 0; i < lateLen; i++) {
            TriggerRef.Bind(made, late[i]);
        }
    }

    public static void Initialize()
    {
    }
}
