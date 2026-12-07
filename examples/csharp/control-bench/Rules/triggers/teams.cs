using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.ControlBench.Simulation.BenchModule;
using static Examples.ControlBench.Simulation.FinaleModule;
using static Examples.ControlBench.Simulation.StateModule;

namespace Examples.ControlBench.Simulation;

internal static class TeamsModule
{
    /** The schedule, in frames after the arena opened. */
    public static long LOOKUP = 600;

    public static long REINFORCE = 610;

    public static long REINFORCE_AT = 700;

    public static long CHRONO = 800;

    public static long BUILDING = 900;

    /** Frames between the building's tries. */
    public static long BUILDING_EVERY = 30;

    /** Reinforcement phases (`TEAM_PHASE`): which action the next Tank Destroyer's `Birth` belongs to. */
    public static long PHASE_REINFORCE = 1;

    public static long PHASE_REINFORCE_AT = 2;

    /** The work of frame `t` after the arena opened. */
    public static void TeamsStep(long t)
    {
        if (t == LOOKUP) {
            Lookups();
        }
        if (!Have(TEAM) || !Have(CHRONO_TEAM)) {
            return;
        }
        if (t == REINFORCE) {
            St(TEAM_PHASE, PHASE_REINFORCE);
            if (Actions.Reinforce(Ld(TEAM)) != Vera20k.Status.Ok) {
                BenchFail("triggers.ev-birth-reinforce", "stock 7 answered an error");
            }
        }
        else {
            if (t == REINFORCE_AT) {
                St(TEAM_PHASE, PHASE_REINFORCE_AT);
                if (Actions.ReinforceAt(Ld(TEAM), Waypoint.Number(1)) != Vera20k.Status.Ok) {
                    BenchFail("triggers.ev-birth-reinforce-at", "stock 80 answered an error");
                }
            }
            else {
                if (t == CHRONO) {
                    if (Actions.ReinforceByChrono(Ld(CHRONO_TEAM), Waypoint.Number(2)) != Vera20k.Status.Ok) {
                        BenchFail("triggers.ev-birth-chrono", "stock 107 answered an error");
                    }
                }
            }
        }
        // The building, at start waypoint 0, 1, 2 and 3 until one takes it.
        var tries = t - BUILDING;
        if (Have(TYPE_GAP) && tries >= 0 && tries < 4 * BUILDING_EVERY && tries % BUILDING_EVERY == 0 && !Marked("triggers.ev-birth-building")) {
            var at = Waypoint.Number((int)(tries / BUILDING_EVERY));
            Actions.CreateBuildingAt(at, Ld(TYPE_GAP), Player());
        }
    }

    /** Keeps a TeamType of `name` in `slot`; false (failed) when the map has none or `name_of` differs. */
    public static bool Team(int slot, string name)
    {
        var id = Sim.Lookup(NameKind.TeamType, name);
        if ((int)id == -1) {
            BenchFail("triggers.team-lookup", "the map has no bench TeamType");
            return false;
        }
        var back = Sim.NameOf(NameKind.TeamType, id);
        if (Sim.LastStatus != Vera20k.Status.Ok || back.ToLowerInvariant() != name.ToLowerInvariant()) {
            BenchFail("triggers.team-lookup", "name_of names another TeamType");
            return false;
        }
        // A type reference (never 0), which the stock actions take.
        St(slot, Types.Make(NameKind.TeamType, id));
        return true;
    }

    /** Keeps TechnoType `name` in `slot` with a `Birth` trigger on it to `fn`. */
    public static void Birth(int slot, string name, System.Action<EventRecord> fn)
    {
        var ty = Rules.TechnoType(name);
        if (ty == Refs.None) {
            BenchFail("triggers.setup", "a retail TechnoType is missing");
            return;
        }
        if (Made(Trigger.On(EventKind.Birth).Bind(ty).Enqueue(Dispatch.OnEvent(fn)).Create())) {
            St(slot, ty);
        }
        else {
            BenchFail("triggers.create", "a Birth trigger could not be made");
        }
    }

    /** The TeamTypes by name, with their names read back, and the `Birth` triggers on the members' and the building's types. */
    public static void Lookups()
    {
        if (!Team(TEAM, "BenchTeam")) {
            return;
        }
        if (!Team(CHRONO_TEAM, "BenchChronoTeam")) {
            return;
        }
        Mark("triggers.team-lookup");
        Birth(TYPE_TNKD, UnitNames.TankDestroyer, OnBirthTeam);
        Birth(TYPE_SNIPE, UnitNames.Sniper, OnBirthChrono);
        Birth(TYPE_GAP, BuildingNames.GapGenerator, OnBirthBuilding);
    }

    // Which `Birth` trigger delivered the record (the Rust keys).
    public static int BIRTH_TEAM = 0;

    public static int BIRTH_CHRONO = 1;

    public static int BIRTH_BUILDING = 2;

    public static void OnBirthTeam(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        Record(r, BIRTH_TEAM);
    }

    public static void OnBirthChrono(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        Record(r, BIRTH_CHRONO);
    }

    public static void OnBirthBuilding(EventRecord r)
    {
        if (FinaleStarted()) {
            return;
        }
        Record(r, BIRTH_BUILDING);
    }

    /** A `Birth` of this file's triggers: the player's new object. */
    public static void Record(EventRecord r, int which)
    {
        var made = r.Subject;
        if (!Is(made, Prop.Owner, Player())) {
            BenchFail("triggers.ev-birth-team", "the new object is not the player's");
            return;
        }
        var name = "";
        if (which == BIRTH_TEAM && Ld(TEAM_PHASE) == PHASE_REINFORCE) {
            name = "triggers.ev-birth-reinforce";
        }
        else {
            if (which == BIRTH_TEAM && Ld(TEAM_PHASE) == PHASE_REINFORCE_AT) {
                name = "triggers.ev-birth-reinforce-at";
            }
            else {
                if (which == BIRTH_CHRONO) {
                    name = "triggers.ev-birth-chrono";
                }
                else {
                    if (which == BIRTH_BUILDING) {
                        name = "triggers.ev-birth-building";
                    }
                    else {
                        return;
                    }
                }
            }
        }
        Mark(name);
        // A member's team, where the engine reads it.
        if (which != BIRTH_BUILDING) {
            var team = Sim.Get(made, Prop.Team);
            if (Sim.LastStatus == Vera20k.Status.Ok && team != 0 && team != Refs.None) {
                Mark("triggers.prop-team");
            }
        }
        Actions.Remove(made);
    }

    public static void Initialize()
    {
    }
}
