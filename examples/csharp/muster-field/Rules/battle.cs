using System;
using System.Collections.Generic;
using Vera20k;
using ContentApi = Examples.MusterField.Shared.SharedContentModule;
using static Examples.MusterField.Shared.SharedDataIndexModule;
using WavesApi = Examples.MusterField.Shared.SharedWavesModule;
using PerksApi = Examples.MusterField.Simulation.PerksModule;
using StateApi = Examples.MusterField.Simulation.StateModule;
using static Examples.MusterField.Simulation.TextModule;
using WorldApi = Examples.MusterField.Simulation.WorldModule;

using Examples.MusterField.Shared;

namespace Examples.MusterField.Simulation;

internal static class BattleModule
{
    /** Frames both sides look at each other. */
    public static int FACE_OFF = 45;

    /** Timer seconds of fighting (15 frames each). */
    public static int FIGHT_SECONDS = 120;

    /**
     * What the raiders' fire and armor are multiplied by against a champion
     * fielded alone, so that no champion clears a wave by itself.
     */
    public static long SURROUND = 6 * Refs.FixedOne;

    /** Frames the field is left as it is once a side is gone. */
    public static int AFTERMATH = 30;

    /** Frames between two looks at one side's targets. */
    public static int LOOK = 15;

    /** Frames without a hit on either side after which everyone closes in. */
    public static int STANDOFF = 120;

    /** Frames that closing in is left to work before targets are looked at. */
    public static int CLOSING = 45;

    /** Frames between two counts of the living. */
    public static int COUNT = 3;

    public static long FACING_OFF = 0;

    public static long FIGHTING = 1;

    public static long WON = 2;

    public static long LOST = 3;

    public static long IDLE = 4;

    /** `tick`'s results: nothing decided yet, a loss, a win. */
    public static int UNDECIDED = -1;

    public static int REPORT_LOST = 0;

    public static int REPORT_WON = 1;

    /** The decided battle's kills, with `tick`'s report. */
    public static long reportKills = 0;

    public static long stage = IDLE;

    /** The frame the stage ends. */
    public static long until = 0;

    public static long arrivedCount = 0;

    /** The health on the field at the last count, and when that last changed. */
    public static long fieldHealth = 0;

    public static long hitAt = 0;

    /** No look at targets before this frame. */
    public static long lookAt = 0;

    public static int FIGHTERS = MAX_COMPANY + MAX_RAIDERS;

    // Per fighter, the company first: its index in `NATURES`, whether it is a
    // vehicle, and looks in a row it spent unable to get at its target.
    public static long[] NATURE = new long[FIGHTERS];

    public static long[] IS_VEHICLE = new long[FIGHTERS];

    public static long[] STUCK = new long[FIGHTERS];

    // -------------------------------------------------------------- Targets
    // What a weapon is for.
    public static int BOTH = 0;

    public static int FOOT = 1;

    /** All but harmless to armor. */
    public static int FOOT_ONLY = 2;

    public static int ARMOR = 3;

    /** All but harmless to foot. */
    public static int ARMOR_ONLY = 4;

    // From the weapons' Range and Verses in `rulesmd.ini`. The first stands in
    // for a type that is not listed. Its reach is in cells, rounded up.
    public static string[] NATURE_ID = ["", UnitNames.GI, UnitNames.Conscript, UnitNames.Initiate, UnitNames.FlakTrooper, UnitNames.FlakTrack, UnitNames.GattlingTank, UnitNames.Sniper, UnitNames.NavySeal, UnitNames.TeslaTrooper, UnitNames.Brute, UnitNames.TeslaTank, UnitNames.PrismTank, UnitNames.GrizzlyTank, UnitNames.LasherTank, UnitNames.RhinoTank, UnitNames.ApocalypseTank, UnitNames.TankDestroyer];

    public static int[] NATURE_SUITS = [BOTH, FOOT, FOOT, FOOT, FOOT, FOOT, FOOT, FOOT_ONLY, FOOT_ONLY, BOTH, BOTH, BOTH, BOTH, ARMOR, ARMOR, ARMOR, ARMOR, ARMOR_ONLY];

    public static int[] NATURE_REACH = [6, 4, 4, 5, 5, 5, 6, 14, 6, 3, 2, 4, 10, 5, 5, 6, 6, 5];

    // All in half cells.
    public static int CROWDED = 3;

    public static int CHANGE_OF_MIND = 6;

    public static int BLOCKED = 40;

    /** How much farther a target of the wrong sort looks. */
    public static int Misfit(int suits, bool vehicle)
    {
        if (suits == FOOT && vehicle) {
            return 20;
        }
        if (suits == FOOT_ONLY && vehicle) {
            return 120;
        }
        if (suits == ARMOR && !vehicle) {
            return 16;
        }
        if (suits == ARMOR_ONLY && !vehicle) {
            return 60;
        }
        return 0;
    }

    // --------------------------------------------------------------- Ground
    // The eight ways out of camp, named as the screen shows it; `steps` to
    // where the front rank appears, about 16 cells.
    public static int[] SIDE_DX = [0, 1, 0, -1, 1, 1, -1, -1];

    public static int[] SIDE_DY = [1, 0, -1, 0, 1, -1, 1, -1];

    public static int[] SIDE_STEPS = [16, 16, 16, 16, 12, 12, 12, 12];

    public static int SIDES = 8;

    /** Ranks behind the front, then ahead of it where the map ends. */
    public static int[] DEPTHS = [0, 1, 2, 3, 4, -1, -2, -3, -4, 5, 6];

    public static int[] LATERALS = [0, -1, 1, -2, 2, -3, 3, -4, 4, -5, 5];

    /** Cells tried per battle for each of the two passes of `spawn`. */
    public static int ATTEMPTS = 400;

    // Cell diagonals kept clear of the map's edges (LocalSize leaves about so
    // many out of sight).
    public static int EDGE_TOP = 10;

    public static int EDGE_BOTTOM = 14;

    public static int EDGE_SIDE = 5;

    /** The ground known around the camp, this far either way. */
    public static int HALF = 20;

    public static int SPAN = 2 * HALF + 1;

    /**
     * Bit `x` of row `y`: a vehicle gets from the camp to that cell over
     * terrain. Trees, walls and units are met by `CreateObject`'s refusals.
     */
    public static long[] REACHED = new long[SPAN];

    public static long surveyed = Refs.None;

    public static long frontAt = 0;

    // ---------------------------------------------------------------- Start
    public static string[] LINEUP = new string[MAX_RAIDERS];

    public static int lineupLen = 0;

    /** The wave's types, unit by unit, into `LINEUP`. */
    public static void LineUp(Wave wave)
    {
        lineupLen = 0;
        for (var at = 0; at < wave.squads.Length; at++) {
            var squad = wave.squads[at];
            for (var n = 0; n < squad.count && lineupLen < MAX_RAIDERS; n++) {
                LINEUP[lineupLen] = squad.id;
                lineupLen++;
            }
        }
    }

    /** Creates the wave's raiders, starts the countdown and sends both sides in. */
    public static void Start()
    {
        var now = Sim.Frame();
        var wave = WavesApi.Get(StateApi.wave);
        for (var at = 0; at < MAX_RAIDERS; at++) {
            StateApi.raiders[at] = Refs.None;
        }
        for (var at = 0; at < FIGHTERS; at++) {
            STUCK[at] = 0;
        }
        var side = Spawn(wave);
        var fielded = 0;
        var champions = 0;
        for (var at = 0; at < MAX_COMPANY; at++) {
            var unit = StateApi.UnitOf(at);
            if (unit != Refs.None && !StateApi.IsEmpty(at) && WorldApi.Alive(unit)) {
                var kind = StateApi.KindOf(at);
                var id = kind < ContentApi.MERCS.Length ? ContentApi.MERCS[kind].id : "";
                Enlist(at, unit, id);
                fielded++;
                if (StateApi.IsChampion(at)) {
                    champions++;
                }
            }
            else {
                StateApi.memberUnit[at] = Refs.None;
            }
        }
        PerksApi.BattleStarted();
        var arrived = arrivedCount;
        if (arrived == 0) {
            // Nowhere to stand on this map: the wave counts as beaten, or the
            // same wave would come back until the banners were gone.
            Sim.Log("袭击者找不到进攻营地的路，此波不战而胜。");
            stage = WON;
            until = (long)(now + AFTERMATH);
            return;
        }
        for (var slot = 0; slot < FIGHTERS; slot++) {
            var unit = Fighter(slot);
            if (unit != Refs.None) {
                // They lapse by themselves, so nothing is left to release.
                Modifier.Multiply(unit, Prop.SpeedMultiplier, 0, FACE_OFF);
                Modifier.OverrideWith(unit, Prop.DisableWeapons, 1, FACE_OFF);
            }
        }
        var alone = fielded == 1 && champions == 1;
        if (alone) {
            for (var at = 0; at < MAX_RAIDERS; at++) {
                var unit = StateApi.raiders[at];
                if (unit != Refs.None) {
                    Modifier.Multiply(unit, Prop.FirepowerMultiplier, SURROUND, -1);
                    Modifier.Multiply(unit, Prop.ArmorMultiplier, SURROUND, -1);
                }
            }
        }
        stage = FACING_OFF;
        until = (long)(now + FACE_OFF);
        CountDown(FACE_OFF / 15);
        Say(new Line().Text("【").Text(wave.name).Text("】").Num(arrived).Text("名袭击者自").Text(FRONT_NAMES[side]).Text("来，").Num((long)(FACE_OFF / 15)).Text("秒后交战。").Text(alone ? "精锐孤军被围，敌攻防×6。" : ""));
    }

    /**
     * Every frame of a battle; the report (`REPORT_WON`, `REPORT_LOST`, with
     * `reportKills`) once it is decided, else `UNDECIDED`. By then the field is
     * clear of both sides and the timer stands.
     */
    public static int Tick(int now)
    {
        var over = (long)now >= until;
        if (stage == FACING_OFF) {
            if (!over) {
                return UNDECIDED;
            }
            stage = FIGHTING;
            until = (long)(now + FIGHT_SECONDS * 15);
            CountDown(FIGHT_SECONDS);
            hitAt = (long)now;
            lookAt = (long)now;
            Look(true);
            Look(false);
        }
        else {
            if (stage == FIGHTING) {
                if (now % COUNT == 0 || over) {
                    CountLiving();
                    if (livingHealth != fieldHealth) {
                        fieldHealth = livingHealth;
                        hitAt = (long)now;
                    }
                    else {
                        if ((long)now - hitAt >= (long)STANDOFF) {
                            hitAt = (long)now;
                            lookAt = (long)(now + CLOSING);
                            CloseIn();
                        }
                    }
                    // Both gone is a loss, as is a raider left when time is up.
                    if (livingOurs == 0 || livingTheirs == 0) {
                        stage = livingOurs > 0 ? WON : LOST;
                        until = (long)(now + AFTERMATH);
                        Actions.TimerStop();
                        return UNDECIDED;
                    }
                    if (over) {
                        Sim.Log("时间到，袭击者仍在场上。");
                        return Close(false);
                    }
                }
                if ((long)now < lookAt) {
                    return UNDECIDED;
                }
                var phase = now % LOOK;
                if (phase == 0) {
                    Look(true);
                }
                else {
                    if (phase == 7) {
                        Look(false);
                    }
                }
            }
            else {
                if ((stage == WON || stage == LOST) && over) {
                    return Close(stage == WON);
                }
            }
        }
        return UNDECIDED;
    }

    public static int Close(bool won)
    {
        CountLiving();
        reportKills = Math.Max(arrivedCount - livingTheirs, 0);
        Actions.TimerStop();
        WorldApi.ClearForces(StateApi.Player());
        WorldApi.ClearForces(StateApi.Enemy());
        for (var at = 0; at < MAX_COMPANY; at++) {
            StateApi.memberUnit[at] = Refs.None;
        }
        for (var at = 0; at < MAX_RAIDERS; at++) {
            StateApi.raiders[at] = Refs.None;
        }
        arrivedCount = 0;
        stage = IDLE;
        return won ? REPORT_WON : REPORT_LOST;
    }

    public static void CountDown(int seconds)
    {
        Actions.TimerSet(seconds);
        Actions.TimerStart();
    }

    public static long livingOurs = 0;

    public static long livingTheirs = 0;

    public static long livingHealth = 0;

    /** Forgets the dead; counts the living of both sides and their health. */
    public static void CountLiving()
    {
        long ours = 0;
        long theirs = 0;
        long health = 0;
        for (var slot = 0; slot < FIGHTERS; slot++) {
            var unit = Fighter(slot);
            if (unit == Refs.None) {
                continue;
            }
            // A unit that no longer answers is gone.
            var left = Sim.Get(unit, Prop.Health);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                left = 0;
            }
            var living = left > 0;
            health += Math.Max(left, 0);
            if (slot < MAX_COMPANY) {
                if (living) {
                    ours++;
                }
                else {
                    StateApi.memberUnit[slot] = Refs.None;
                }
            }
            else {
                if (living) {
                    theirs++;
                }
                else {
                    StateApi.raiders[slot - MAX_COMPANY] = Refs.None;
                }
            }
        }
        livingOurs = ours;
        livingTheirs = theirs;
        livingHealth = health;
    }

    /**
     * Moves every unit toward the middle of the other side: in reach is not
     * always able to hit, over a cliff or behind a building. The next looks
     * send them at their targets again.
     */
    public static void CloseIn()
    {
        var sumX = new int[2];
        var sumY = new int[2];
        var counts = new int[2];
        for (var slot = 0; slot < FIGHTERS; slot++) {
            var unit = Fighter(slot);
            if (unit == Refs.None) {
                continue;
            }
            var cell = WorldApi.CellOf(unit);
            if (cell == Refs.None) {
                continue;
            }
            var side = slot >= MAX_COMPANY ? 1 : 0;
            sumX[side] += Cell.X(cell);
            sumY[side] += Cell.Y(cell);
            counts[side] += 1;
        }
        for (var slot = 0; slot < FIGHTERS; slot++) {
            var unit = Fighter(slot);
            if (unit == Refs.None) {
                continue;
            }
            var side = slot < MAX_COMPANY ? 1 : 0;
            if (counts[side] > 0) {
                var x = sumX[side] / counts[side];
                var y = sumY[side] / counts[side];
                Actions.SetMission(unit, Mission.Move, Cell.At(x, y));
            }
        }
    }

    /** Fighter `slot`'s unit, the company first; `NO_HANDLE` for none. */
    public static long Fighter(int slot)
    {
        if (slot < MAX_COMPANY) {
            return StateApi.memberUnit[slot];
        }
        var at = slot - MAX_COMPANY;
        return at < MAX_RAIDERS ? StateApi.raiders[at] : Refs.None;
    }

    public static void Enlist(int slot, long unit, string id)
    {
        var kind = 0;
        for (var at = 0; at < NATURE_ID.Length; at++) {
            if (NATURE_ID[at] == id) {
                kind = at;
                break;
            }
        }
        NATURE[slot] = kind;
        var category = Sim.Get(unit, Prop.Category);
        IS_VEHICLE[slot] = Sim.LastStatus == Vera20k.Status.Ok && category == 1 ? 1 : 0;
    }

    public static long[] FOE_UNIT = new long[MAX_RAIDERS];

    public static int[] FOE_X = new int[MAX_RAIDERS];

    public static int[] FOE_Y = new int[MAX_RAIDERS];

    public static bool[] FOE_VEHICLE = new bool[MAX_RAIDERS];

    /** How many of the looking side are on it. */
    public static int[] FOE_TAKEN = new int[MAX_RAIDERS];

    /** Each fighter's present target as an index into the foes, −1 for none. */
    public static int[] PRESENT = new int[FIGHTERS];

    /**
     * Sees that each unit of one side fights what it best can: the nearest
     * foe, farther for a misfit or a crowded one.
     */
    public static void Look(bool company)
    {
        var ownFrom = company ? 0 : MAX_COMPANY;
        var ownTo = company ? MAX_COMPANY : FIGHTERS;
        var otherFrom = company ? MAX_COMPANY : 0;
        var otherTo = company ? FIGHTERS : MAX_COMPANY;
        var count = 0;
        for (var slot = otherFrom; slot < otherTo; slot++) {
            var unit = Fighter(slot);
            if (unit == Refs.None) {
                continue;
            }
            var cell = WorldApi.CellOf(unit);
            if (cell == Refs.None) {
                continue;
            }
            if (count < MAX_RAIDERS) {
                FOE_UNIT[count] = unit;
                FOE_X[count] = Cell.X(cell);
                FOE_Y[count] = Cell.Y(cell);
                FOE_VEHICLE[count] = IS_VEHICLE[slot] == 1;
                FOE_TAKEN[count] = 0;
                count++;
            }
        }
        if (count == 0) {
            return;
        }
        // Everyone's present target first, so that crowds are known.
        for (var slot = 0; slot < FIGHTERS; slot++) {
            PRESENT[slot] = -1;
        }
        for (var slot = ownFrom; slot < ownTo; slot++) {
            var unit = Fighter(slot);
            if (unit == Refs.None) {
                continue;
            }
            var target = Sim.Get(unit, Prop.Target);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                target = Refs.None;
            }
            var at = -1;
            for (var foe = 0; foe < count; foe++) {
                if (FOE_UNIT[foe] == target) {
                    at = foe;
                    break;
                }
            }
            if (at >= 0) {
                FOE_TAKEN[at] += 1;
            }
            PRESENT[slot] = at;
        }
        for (var slot = ownFrom; slot < ownTo; slot++) {
            var unit = Fighter(slot);
            if (unit == Refs.None) {
                continue;
            }
            var cell = WorldApi.CellOf(unit);
            if (cell == Refs.None) {
                continue;
            }
            var x = Cell.X(cell);
            var y = Cell.Y(cell);
            var kind = (int)Math.Min(NATURE[slot], (long)(NATURE_ID.Length - 1));
            var suits = NATURE_SUITS[kind];
            var present = PRESENT[slot];
            long stuck = 0;
            if (present >= 0) {
                // Out of reach and not under way: a lost order or no way there.
                if (HalfCells(x - FOE_X[present], y - FOE_Y[present]) > 2 * NATURE_REACH[kind] + 3) {
                    var moving = Sim.Get(unit, Prop.Moving);
                    if (Sim.LastStatus == Vera20k.Status.Ok && moving == 0) {
                        stuck = STUCK[slot] + 1;
                    }
                }
            }
            STUCK[slot] = stuck;
            var best = -1;
            int least = 0;
            int kept = int.MaxValue;
            for (var at = 0; at < count; at++) {
                var mine = present == at;
                var score = HalfCells(x - FOE_X[at], y - FOE_Y[at]) + Misfit(suits, FOE_VEHICLE[at]) + CROWDED * (FOE_TAKEN[at] - (mine ? 1 : 0));
                if (mine) {
                    if (stuck >= 2) {
                        score += BLOCKED;
                    }
                    kept = score;
                }
                if (best < 0 || score < least) {
                    best = at;
                    least = score;
                }
            }
            if (best < 0) {
                continue;
            }
            var chosen = best;
            if (present >= 0) {
                if (kept <= least + CHANGE_OF_MIND) {
                    if (stuck == 0) {
                        continue;
                    }
                    chosen = present;
                }
                FOE_TAKEN[present] -= 1;
            }
            FOE_TAKEN[chosen] += 1;
            // A module's own order does not ask its own `CommandAllowed`.
            Actions.SetMissionOn(unit, Mission.Attack, FOE_UNIT[chosen]);
        }
    }

    /** A distance in half cells, close to the straight line. */
    public static int HalfCells(int dx, int dy)
    {
        var ax = Math.Abs(dx);
        var ay = Math.Abs(dy);
        return 2 * Math.Max(ax, ay) + Math.Min(ax, ay);
    }

    // --------------------------------------------------------------- Ground
    /** The side the raiders will come from, for the muster's line. */
    public static string FrontName()
    {
        return FRONT_NAMES[Front()];
    }

    /** `front`'s index in `SIDES` and `FRONT_NAMES`, for the interface. */
    public static long FrontIndex()
    {
        Front();
        return frontAt;
    }

    /** `standing`'s counts: the company standing, the raiders standing, the raiders that came. */
    public static long standingOurs = 0;

    public static long standingTheirs = 0;

    public static long standingArrived = 0;

    /**
     * The company standing, the raiders standing and the raiders that came,
     * for the interface, into `standing*`. Reads only: `countLiving` forgets
     * the dead.
     */
    public static void Standing()
    {
        standingOurs = 0;
        standingTheirs = 0;
        standingArrived = 0;
        if (stage == IDLE) {
            return;
        }
        for (var slot = 0; slot < FIGHTERS; slot++) {
            var unit = Fighter(slot);
            if (unit == Refs.None) {
                continue;
            }
            var health = Sim.Get(unit, Prop.Health);
            if (Sim.LastStatus == Vera20k.Status.Ok && health > 0) {
                if (slot < MAX_COMPANY) {
                    standingOurs++;
                }
                else {
                    standingTheirs++;
                }
            }
        }
        standingArrived = arrivedCount;
    }

    /** The index of the side the raiders come from. */
    public static int Front()
    {
        var camp = StateApi.Camp();
        if (surveyed != camp) {
            surveyed = camp;
            Survey(camp);
            var bestAt = 0;
            var bestOpen = -1;
            for (var at = 0; at < SIDES; at++) {
                var open = Openness(at);
                if (open > bestOpen) {
                    bestAt = at;
                    bestOpen = open;
                }
            }
            frontAt = bestAt;
        }
        return (int)Math.Min(frontAt, (long)(SIDES - 1));
    }

    public static ulong[] OPEN_ROWS = new ulong[SPAN];

    public static ulong[] FLOOD = new ulong[SPAN];

    /** Reads the ground around the camp and floods it from there. */
    public static void Survey(long camp)
    {
        var west = Cell.X(camp) - HALF;
        var north = Cell.Y(camp) - HALF;
        var corner = Cell.At(Math.Max(west, 0), Math.Max(north, 0));
        Inside(camp, west, north);
        // The closed cells are few, and each one found costs operations.
        var blocked = Query.Cells().Within(corner, SPAN, SPAN).Where(Prop.Passable_Track, Op.Eq, 0);
        RuleOut(blocked, west, north);
        for (var y = 0; y < SPAN; y++) {
            FLOOD[y] = 0;
        }
        // From the open cell nearest the camp.
        var seeded = false;
        for (var ring = 0; ring <= 4 && !seeded; ring++) {
            for (var dy = -ring; dy <= ring && !seeded; dy++) {
                for (var dx = -ring; dx <= ring; dx++) {
                    var x = HALF + dx;
                    var y = HALF + dy;
                    if (((OPEN_ROWS[y] >> (int)x) & 1) == 1) {
                        FLOOD[y] = ((ulong)1) << (int)x;
                        seeded = true;
                        break;
                    }
                }
            }
        }
        while (true) {
            var grown = false;
            // Down, then up: few rounds even round a bend.
            for (var step = 0; step < 2 * SPAN; step++) {
                var y = step < SPAN ? step : 2 * SPAN - 1 - step;
                var before = FLOOD[y];
                var row = before;
                if (y > 0) {
                    row |= FLOOD[y - 1];
                }
                if (y + 1 < SPAN) {
                    row |= FLOOD[y + 1];
                }
                row &= OPEN_ROWS[y];
                while (true) {
                    var wider = (row | (row << 1) | (row >> 1)) & OPEN_ROWS[y];
                    if (wider == row) {
                        break;
                    }
                    row = wider;
                }
                if (row != before) {
                    FLOOD[y] = row;
                    grown = true;
                }
            }
            if (!grown) {
                break;
            }
        }
        for (var y = 0; y < SPAN; y++) {
            REACHED[y] = (long)FLOOD[y];
        }
    }

    public static bool Reached(int dx, int dy)
    {
        var x = dx + HALF;
        var y = dy + HALF;
        if (x < 0 || x >= SPAN || y < 0 || y >= SPAN) {
            return false;
        }
        return (((ulong)REACHED[y] >> (int)x) & 1) == 1;
    }

    /** Steps from (`x`, `y`) along (`dx`, `dy`) that stay on the map, up to 31. */
    public static int StepsToEdge(int x, int y, int dx, int dy)
    {
        var onMap = 0;
        var beyond = 32;
        while (beyond - onMap > 1) {
            var step = (onMap + beyond) / 2;
            var sx = x + dx * step;
            var sy = y + dy * step;
            var found = false;
            if (sx >= 0 && sy >= 0) {
                Sim.Get(Cell.At(sx, sy), Prop.LandType);
                found = Sim.LastStatus == Vera20k.Status.Ok;
            }
            if (found) {
                onMap = step;
            }
            else {
                beyond = step;
            }
        }
        return onMap;
    }

    /**
     * The cells within the map into `OPEN_ROWS`, less the rows along its edge
     * that the player does not see. The map is a diamond: each edge is found
     * straight across it from the camp, in a few reads.
     */
    public static void Inside(long camp, int west, int north)
    {
        var x = Cell.X(camp);
        var y = Cell.Y(camp);
        // The screen's top, bottom, left and right, in cells each a diagonal.
        var top = x + y - Math.Max(2 * StepsToEdge(x, y, -1, -1) - EDGE_TOP, 0);
        var bottom = x + y + Math.Max(2 * StepsToEdge(x, y, 1, 1) - EDGE_BOTTOM, 0);
        var left = x - y - Math.Max(2 * StepsToEdge(x, y, -1, 1) - EDGE_SIDE, 0);
        var right = x - y + Math.Max(2 * StepsToEdge(x, y, 1, -1) - EDGE_SIDE, 0);
        for (var at = 0; at < SPAN; at++) {
            var row = north + at;
            var first = Math.Max(Math.Max(Math.Max(top - row, left + row) - west, -west), 0);
            var last = Math.Min(Math.Min(bottom - row, right + row) - west, SPAN - 1);
            OPEN_ROWS[at] = 0;
            if (row >= 0 && first <= last) {
                OPEN_ROWS[at] = ((((ulong)1) << (int)(last + 1)) - 1) & ~((((ulong)1) << (int)first) - 1);
            }
        }
    }

    public static long[] FOUND_CELLS = new long[256];

    /** Clears the cells `query` finds. */
    public static void RuleOut(Query query, int west, int north)
    {
        long after = 0;
        while (true) {
            var page = query.Page(FOUND_CELLS, after);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                break;
            }
            var count = page.Count;
            var next = page.Next;
            for (var at = 0; at < count && at < FOUND_CELLS.Length; at++) {
                var cell = FOUND_CELLS[at];
                var row = Cell.Y(cell) - north;
                if (row >= 0 && row < SPAN) {
                    var bit = (Cell.X(cell) - west) & 63;
                    OPEN_ROWS[row] &= ~(((ulong)1) << bit);
                }
            }
            if (next == 0) {
                break;
            }
            after = next;
        }
    }

    // `along`: from the camp, `out` steps toward side `side` and `across` to the right of it.
    public static int AlongX(int side, int @out, int across)
    {
        return SIDE_DX[side] * @out - SIDE_DY[side] * across;
    }

    public static int AlongY(int side, int @out, int across)
    {
        return SIDE_DY[side] * @out + SIDE_DX[side] * across;
    }

    public static int[] ACROSS_FRONT = [-4, -2, 0, 2, 4];

    public static int[] BACK_FRONT = [0, 2, 4];

    public static int[] ACROSS_WAY = [-2, 0, 2];

    /** How open the ground is where a wave would stand and on its way in. */
    public static int Openness(int side)
    {
        var steps = SIDE_STEPS[side];
        var open = 0;
        // A sample of the cells: this runs for every side in one frame.
        for (var a = 0; a < ACROSS_FRONT.Length; a++) {
            for (var b = 0; b < BACK_FRONT.Length; b++) {
                var @out = steps + BACK_FRONT[b];
                if (Reached(AlongX(side, @out, ACROSS_FRONT[a]), AlongY(side, @out, ACROSS_FRONT[a]))) {
                    open += 6;
                }
            }
        }
        for (var a = 0; a < ACROSS_WAY.Length; a++) {
            // As many samples for a diagonal as for a straight way in.
            for (var part = 1; part <= 6; part++) {
                var @out = (steps * part) / 6;
                if (Reached(AlongX(side, @out, ACROSS_WAY[a]), AlongY(side, @out, ACROSS_WAY[a]))) {
                    open += 4;
                }
            }
        }
        return open;
    }

    /** `spawn`'s progress through `LINEUP`. */
    public static int nextRaider = 0;

    public static int attempts = 0;

    /**
     * Tries to place the next raider at camp + (`dx`, `dy`). False when the
     * attempts are used up (nothing was tried).
     */
    public static bool TryPlace(int dx, int dy)
    {
        if (attempts >= ATTEMPTS) {
            return false;
        }
        attempts++;
        var id = LINEUP[nextRaider];
        var ty = Rules.TechnoType(id);
        if (ty == Refs.None) {
            nextRaider++;
            return true;
        }
        var unit = Actions.CreateObject(WorldApi.Offset(StateApi.Camp(), dx, dy), ty, StateApi.Enemy());
        if (Sim.LastStatus == Vera20k.Status.Ok) {
            var arrived = (int)arrivedCount;
            StateApi.raiders[arrived] = unit;
            Enlist(MAX_COMPANY + arrived, unit, id);
            arrivedCount = arrived + 1;
            nextRaider++;
        }
        return true;
    }

    public static bool[] TRIED = new bool[SIDES];

    /**
     * Places the wave in ranks on the most open side. What does not fit goes
     * to the next most open one; failing all, to any cell away from the camp.
     * Returns the side most of it came from.
     */
    public static int Spawn(Wave wave)
    {
        var first = Front();
        for (var at = 0; at < SIDES; at++) {
            TRIED[at] = false;
        }
        LineUp(wave);
        nextRaider = 0;
        attempts = 0;
        arrivedCount = 0;
        var side = first;
        long mainCount = 0;
        var mainSide = first;
        var spent = false;
        for (var round = 0; round < SIDES && !spent; round++) {
            TRIED[side] = true;
            var before = arrivedCount;
            var steps = SIDE_STEPS[side];
            var done = false;
            for (var d = 0; d < DEPTHS.Length && !done && !spent; d++) {
                for (var l = 0; l < LATERALS.Length; l++) {
                    if (nextRaider >= lineupLen) {
                        done = true;
                        break;
                    }
                    var @out = steps + DEPTHS[d];
                    var dx = AlongX(side, @out, LATERALS[l]);
                    var dy = AlongY(side, @out, LATERALS[l]);
                    if (!Reached(dx, dy)) {
                        continue;
                    }
                    if (!TryPlace(dx, dy)) {
                        spent = true;
                        break;
                    }
                }
            }
            if (spent) {
                break;
            }
            if (arrivedCount - before > mainCount) {
                mainCount = arrivedCount - before;
                mainSide = side;
            }
            if (nextRaider >= lineupLen) {
                break;
            }
            var nextSide = -1;
            var most = 0;
            for (var at = 0; at < SIDES; at++) {
                if (!TRIED[at]) {
                    var open = Openness(at);
                    if (nextSide < 0 || open > most) {
                        nextSide = at;
                        most = open;
                    }
                }
            }
            if (nextSide < 0) {
                break;
            }
            side = nextSide;
        }
        if (arrivedCount == 0) {
            // No reachable ground: rings around the camp, the farthest first.
            nextRaider = 0;
            attempts = 0;
            var stop = false;
            for (var ring = 16; ring >= 4 && !stop; ring--) {
                for (var step = 0; step < 8 * ring; step++) {
                    if (nextRaider >= lineupLen) {
                        stop = true;
                        break;
                    }
                    var alongEdge = (step % (2 * ring)) - ring;
                    var edge = step / (2 * ring);
                    int dx;
                    int dy;
                    if (edge == 0) {
                        dx = alongEdge;
                        dy = -ring;
                    }
                    else {
                        if (edge == 1) {
                            dx = ring;
                            dy = alongEdge;
                        }
                        else {
                            if (edge == 2) {
                                dx = -alongEdge;
                                dy = ring;
                            }
                            else {
                                dx = -ring;
                                dy = -alongEdge;
                            }
                        }
                    }
                    if (!TryPlace(dx, dy)) {
                        stop = true;
                        break;
                    }
                }
            }
        }
        return mainSide;
    }

    public static void Initialize()
    {
    }
}
