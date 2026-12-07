using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.ControlBench.Simulation.BenchModule;
using BasicsApi = Examples.ControlBench.Simulation.BasicsModule;
using TriggersApi = Examples.ControlBench.Simulation.TriggersModule;
using CombatApi = Examples.ControlBench.Simulation.CombatModule;
using MovementApi = Examples.ControlBench.Simulation.MovementModule;
using static Examples.ControlBench.Simulation.FinaleModule;

namespace Examples.ControlBench.Simulation;

internal static class EntryModule
{
    // ------------------------------------------------------------ Rules stage
    /**
     * The rules stage's marks: the initialization ran before `onRules`,
     * `Rules.get` reads a retail key, TechnoType names and their properties
     * answer there, and a `Rules.set` of a type's `Cost` is what the match's
     * type reads.
     */
    public static string[] RULES_MARKS = ["rules.init", "rules.get", "rules.type-lookup", "rules.set"];

    /** The type and the cost `onRules` gives it. No one builds the Yuri Gattling tank in the bench's match. */
    public static string SET_TYPE = UnitNames.GattlingTank;

    public static long SET_COST = 1234;

    public static string SET_COST_TEXT = "1234";

    /** The initialization ran; `onRules` wrote the cost. */
    public static bool initRan = false;

    public static bool costSet = false;

    public static void RulesStage()
    {
        if (initRan && Sim.Frame() == 0) {
            Mark("rules.init");
        }
        // The GI's Strength, as text and as the type's property.
        var gi = Rules.TechnoType(UnitNames.GI);
        var text = Parse(Rules.Get(UnitNames.GI, RulesKeys.Strength));
        var textOk = Sim.LastStatus == Vera20k.Status.Ok;
        var strength = Sim.Get(gi, Prop.Strength);
        if (gi != Refs.None && textOk && text >= 0 && Sim.LastStatus == Vera20k.Status.Ok && strength == text && text > 0) {
            Mark("rules.get");
        }
        else {
            BenchFail("rules.get", "[E1] Strength did not read as the type's");
        }
        var kind = Rules.TechnoType(SET_TYPE);
        if (kind == Refs.None) {
            BenchFail("rules.type-lookup", "YTNK is not a TechnoType here");
            return;
        }
        var cost = Sim.Get(kind, Prop.Cost);
        if (Sim.LastStatus == Vera20k.Status.Ok && cost > 0 && cost != SET_COST) {
            Mark("rules.type-lookup");
        }
        else {
            BenchFail("rules.type-lookup", "YTNK's Cost did not read");
            return;
        }
        var written = Rules.Set(SET_TYPE, RulesKeys.Cost, SET_COST_TEXT) == Vera20k.Status.Ok;
        if (written) {
            var back = Parse(Rules.Get(SET_TYPE, RulesKeys.Cost));
            written = Sim.LastStatus == Vera20k.Status.Ok && back == SET_COST;
        }
        if (written) {
            costSet = true;
        }
        else {
            BenchFail("rules.set", "the written Cost did not read back");
        }
    }

    /** On the arena's frame: the match's type has the cost `onRules` wrote. */
    public static void RulesCheck()
    {
        if (!costSet) {
            return;
        }
        var kind = Rules.TechnoType(SET_TYPE);
        var cost = Sim.Get(kind, Prop.Cost);
        if (kind != Refs.None && Sim.LastStatus == Vera20k.Status.Ok && cost == SET_COST) {
            Mark("rules.set");
        }
        else {
            BenchFail("rules.set", "the match's YTNK has another Cost");
        }
    }

    // ----------------------------------------------------------------- Report
    /** The areas' marks; the finale's come last. */
    public static string[][] AREAS = [RULES_MARKS, BasicsApi.MARKS, TriggersApi.MARKS, CombatApi.MARKS, MovementApi.MARKS, FinaleModule.MARKS];

    /** Each area's mark hashes, made once here so a report hashes no names. */
    public static long[][] AREA_HASHES = AreaHashes();

    public static long[][] AreaHashes()
    {
        var @out = new long[AREAS.Length][];
        for (var group = 0; group < AREAS.Length; group++) {
            var marks = AREAS[group];
            var hashes = new long[marks.Length];
            for (var i = 0; i < marks.Length; i++) {
                hashes[i] = Hash(marks[i]);
            }
            @out[group] = hashes;
        }
        return @out;
    }

    /** Every `MISSING_EVERY` frames until all are in, each missing mark. */
    public static int MISSING_EVERY = 1500;

    /** Most `BENCH-MISSING` lines a report writes. */
    public static int MISSING_LINES = 24;

    /** The frame (a report frame) the finale begins at even if an area still misses marks. */
    public static int FINALE_DEADLINE = 4800;

    public static bool allDone = false;

    /**
     * Every 300 frames until all are in, `BENCH frame <n>: <reached>/<total>`
     * and every `MISSING_EVERY` frames a line `BENCH-MISSING <mark>` for each
     * missing one. Once the match's areas (`basics` to `movement`) have every
     * mark, or at `FINALE_DEADLINE`, the finale begins; once every mark is in,
     * the one mark `bench.all`.
     */
    public static void Report(int now)
    {
        if (allDone) {
            return;
        }
        var deadline = now >= FINALE_DEADLINE && !FinaleStarted();
        var listMissing = now % MISSING_EVERY == 0 || deadline;
        var listed = 0;
        var total = 0;
        var reached = 0;
        var areasMissing = 0;
        for (var group = 0; group < AREAS.Length; group++) {
            var marks = AREAS[group];
            var hashes = AREA_HASHES[group];
            for (var i = 0; i < marks.Length; i++) {
                var name = marks[i];
                total++;
                if (Contains(unchecked(hashes[i]))) {
                    reached++;
                    continue;
                }
                if (group >= 1 && group < AREAS.Length - 1) {
                    areasMissing++;
                }
                if (listMissing && listed <= MISSING_LINES) {
                    Sim.Log("BENCH-MISSING " + (listed == MISSING_LINES ? "..." : name));
                    listed++;
                }
            }
        }
        Sim.Log("BENCH frame " + now.ToString() + ": " + reached.ToString() + "/" + total.ToString());
        if (reached == total) {
            allDone = true;
            Mark("bench.all");
        }
        else {
            if (areasMissing == 0 || deadline) {
                Begin(now);
            }
        }
    }

    // --------------------------------------------------------------- Lifecycle
    /** The frame the arena opens on: the starting units are on the map by the second frame. */
    public static int OPEN_FRAME = 2;

    /** 0 before the arena opened, −1 when it could not, else its frame. */
    public static int opened = 0;

    public static void Tick()
    {
        var now = Sim.Frame();
        if (opened == 0) {
            if (now < OPEN_FRAME) {
                return;
            }
            if (!FindSides()) {
                opened = -1;
                Sim.Log("BENCH-FAIL arena: needs one human house and a computer opponent");
                return;
            }
            opened = now;
            RulesCheck();
            BasicsApi.Open();
            TriggersApi.Open();
            CombatApi.Open();
            MovementApi.Open();
            return;
        }
        if (opened < 0) {
            return;
        }
        if (FinaleStarted()) {
            FinaleFrame(now);
            if (FinaleDone()) {
                Report(now);
            }
        }
        else {
            BasicsApi.Frame(now);
            TriggersApi.Frame(now);
            CombatApi.Frame(now);
            MovementApi.Frame(now);
        }
        if (now % 300 == 0) {
            Report(now);
        }
    }

    public static void Initialize()
    {
        // The initialization (`vera_init`): top-level code.
        initRan = true;
        BasicsApi.Init();
        TriggersApi.Init();
        CombatApi.Init();
        MovementApi.Init();
    }
}
