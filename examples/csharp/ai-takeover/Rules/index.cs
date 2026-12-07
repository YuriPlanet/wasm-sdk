using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.AiTakeover.Simulation;

internal static class EntryModule
{
    /** Every `Domain` bit: Production, Forces, Abilities, SuperWeapons. */
    public static long ALL_DOMAINS = 0b1111;

    /** Houses this module drives at most. */
    public static int MAX_SEATS = 4;

    /** Units an attack waits for. */
    public static int ATTACK_SIZE = 3;

    /** Frames between attack orders. */
    public static long ATTACK_EVERY = 450;

    /** Units the module trains per house at most, so the credits last. */
    public static long MAX_TRAINED = 24;

    /** `RefuseReason` (appendix 8.3, enum 26) values it reads. */
    public static long REASON_CANNOT_PLACE = 7;

    /** `Factory.<Kind>` indices `TakeProduct` takes. */
    public static long KIND_INFANTRY = 2;

    public static long KIND_VEHICLE = 3;

    // ------------------------------------------------------------------- Sides
    public static string[] SIDE_NAMES = ["Soviet", "Allied"];

    public static int SIDE_COUNT = 2;

    public static int BUILD_STEPS = 4;

    public static int STEP_BARRACKS = 1;

    public static int STEP_WAR_FACTORY = 3;

    /** Type slots per side: MCV, yard, the build order (power plant, barracks, refinery, war factory), infantry, vehicle. */
    public static int SLOT_MCV = 0;

    public static int SLOT_YARD = 1;

    public static int SLOT_BUILD = 2;

    public static int SLOT_INFANTRY = SLOT_BUILD + BUILD_STEPS;

    public static int SLOT_VEHICLE = SLOT_INFANTRY + 1;

    public static int SLOTS = SLOT_VEHICLE + 1;

    /** TechnoType names by side and slot. */
    public static string[] TYPE_NAMES = [UnitNames.SovietMcv, BuildingNames.SovietConstructionYard, BuildingNames.TeslaReactor, BuildingNames.SovietBarracks, BuildingNames.SovietOreRefinery, BuildingNames.SovietWarFactory, UnitNames.Conscript, UnitNames.RhinoTank, UnitNames.AlliedMcv, BuildingNames.AlliedConstructionYard, BuildingNames.AlliedPowerPlant, BuildingNames.AlliedBarracks, BuildingNames.AlliedOreRefinery, BuildingNames.AlliedWarFactory, UnitNames.GI, UnitNames.GrizzlyTank];

    /** Type references by side and slot, resolved once; 0 when the rules lack the type. */
    public static long[] TYPES = new long[SIDE_COUNT * SLOTS];

    public static long Ty(int side, int slot)
    {
        return TYPES[side * SLOTS + slot];
    }

    public static void ResolveTypes()
    {
        for (var i = 0; i < SIDE_COUNT * SLOTS; i++) {
            var found = Rules.TechnoType(TYPE_NAMES[i]);
            if (found != Refs.None) {
                TYPES[i] = found;
            }
            else {
                Sim.Log("ai-takeover: the rules lack " + TYPE_NAMES[i]);
            }
        }
    }

    // ------------------------------------------------------------------- Seats
    /** Claimed houses and what the module remembers of each. */
    public static int seats = 0;

    public static long[] seatHouseOf = new long[MAX_SEATS];

    public static int[] seatSideOf = new int[MAX_SEATS];

    /** Frame of the last `DeployMcv`, 0 before the first; attempts so far. */
    public static long[] deployFrame = new long[MAX_SEATS];

    public static long[] deployTries = new long[MAX_SEATS];

    /** The building last ordered placed, and where; 0 when none waits. */
    public static long[] placingType = new long[MAX_SEATS];

    public static long[] placingCell = new long[MAX_SEATS];

    /** Placements the house could not make (it then tries other cells). */
    public static long[] placeFails = new long[MAX_SEATS];

    /** Whether the infantry and vehicle factories read ready last visit. */
    public static bool[] infantryReady = new bool[MAX_SEATS];

    public static bool[] vehicleReady = new bool[MAX_SEATS];

    /** Units queued so far, and whether the module queued any. */
    public static long[] training = new long[MAX_SEATS];

    /** Frame of the last attack order, 0 before the first. */
    public static long[] attackFrame = new long[MAX_SEATS];

    /** Whether the early tank order (to be turned down) went out. */
    public static bool[] provoked = new bool[MAX_SEATS];

    /** Whether the native AI check ran. */
    public static bool[] idleChecked = new bool[MAX_SEATS];

    /** Visits so far, which picks the seat of each visit. */
    public static long visits = 0;

    /** `find` buffers. */
    public static long[] HOUSES = new long[16];

    public static long[] PAIR = new long[2];

    public static long[] UNITS_PAGE = new long[16];

    public static long[] CELLS = new long[64];

    public static long[] BUILDINGS = new long[32];

    public static long[] ARMY = new long[Vera20k.Order.MaxUnits];

    public static long[] ONE_UNIT = new long[1];

    /** `prop` of `reference`, or `otherwise` when it cannot be read. */
    public static long GetOr(long reference, Prop prop, long otherwise)
    {
        var value = Sim.Get(reference, prop);
        return Sim.LastStatus == Vera20k.Status.Ok ? value : otherwise;
    }

    public static int SeatCount()
    {
        return Math.Min(seats, MAX_SEATS);
    }

    /** The seat of `house`, −1 when the module does not drive it. */
    public static int SeatOf(long house)
    {
        var count = SeatCount();
        for (var seat = 0; seat < count; seat++) {
            if (seatHouseOf[seat] == house) {
                return seat;
            }
        }
        return -1;
    }

    /** The seat that owns `unit`, or −1. */
    public static int SeatOfOwner(long unit)
    {
        var owner = Sim.Get(unit, Prop.Owner);
        return Sim.LastStatus == Vera20k.Status.Ok ? SeatOf(owner) : -1;
    }

    // ------------------------------------------------------------------- Marks
    public static long marks = 0;

    public static long MARK_CLAIM = 1 << 0;

    public static long MARK_DEPLOY = 1 << 1;

    public static long MARK_BUILD = 1 << 2;

    public static long MARK_PLACE = 1 << 3;

    public static long MARK_TRAIN = 1 << 4;

    public static long MARK_ATTACK = 1 << 5;

    public static long MARK_REJECTED = 1 << 6;

    public static long MARK_IDLE = 1 << 7;

    public static long MARK_BASE = 1 << 8;

    /** One-time notes that are not marks. */
    public static long NOTE_NO_CELL = 1 << 16;

    public static long NOTE_NATIVE_BUILT = 1 << 17;

    public static long NOTE_DEPLOY_HEARD = 1 << 18;

    public static long NOTE_NO_SEAT = 1 << 19;

    public static long NOTE_PLAYER_DEFEATED = 1 << 20;

    /** Logs `line` the first time `bit` is marked. */
    public static void Mark(long bit, string line)
    {
        if ((marks & bit) == 0) {
            marks |= bit;
            Sim.Log(line);
        }
    }

    /** Detail lines about orders not carried out, kept few: the log holds the latest 256 lines. */
    public static long detailLines = 0;

    public static long MAX_DETAIL_LINES = 8;

    // ---------------------------------------------------------------- Searches
    /** The first object of `t` that `house` owns, or `NO_HANDLE`. */
    public static long Owned(long house, long t)
    {
        if (t == Refs.None) {
            return Refs.None;
        }
        return Query.Objects().OwnedBy(house).OfType(t).First();
    }

    /**
     * Whether `house` has a `building` standing on the map. `find` also
     * returns the product a factory holds (it exists off the map from the
     * start of production), so the one the building factory holds is not
     * counted.
     */
    public static bool Standing(long house, long building)
    {
        if (building == Refs.None) {
            return false;
        }
        var page = Query.Objects().OwnedBy(house).OfType(building).Page(PAIR, 0);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return false;
        }
        var count = page.Count;
        var held = GetOr(house, Prop.Factory_Building_Type, 0) == building;
        return count > (held ? 1 : 0);
    }

    /** The house's units of `t`, appended to `ARMY` from `len`; the new length. */
    public static int Collect(long house, long t, int from)
    {
        var len = from;
        if (t == Refs.None) {
            return len;
        }
        var find = Query.Objects().OwnedBy(house).OfType(t);
        long after = 0;
        while (len < ARMY.Length) {
            var page = find.Page(UNITS_PAGE, after);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                break;
            }
            var count = page.Count;
            var next = page.Next;
            for (var i = 0; i < count; i++) {
                if (len < ARMY.Length) {
                    ARMY[len++] = UNITS_PAGE[i];
                }
            }
            if (next == 0) {
                break;
            }
            after = next;
        }
        return len;
    }

    /** The first `len` units of `ARMY`, for an order. */
    public static long[] ArmyOf(int len)
    {
        var units = new long[len];
        for (var i = 0; i < len; i++) {
            units[i] = ARMY[i];
        }
        return units;
    }

    /** The cell of the human player's base: a building of theirs, else any of their objects; `NO_HANDLE` for none. */
    public static long EnemyBase()
    {
        long human = Query.Houses().Where(Prop.IsHuman, Op.Eq, 1).First();
        if (human == Refs.None) {
            return Refs.None;
        }
        var target = Query.Objects().OwnedBy(human).Where(Prop.Category, Op.Eq, (long)Category.Building).First();
        if (target == Refs.None) {
            target = Query.Objects().OwnedBy(human).First();
        }
        if (target == Refs.None) {
            return Refs.None;
        }
        var cell = Sim.Get(target, Prop.Cell);
        return Sim.LastStatus == Vera20k.Status.Ok ? cell : Refs.None;
    }

    // ------------------------------------------------------------------ Claims
    /** The side whose MCV or yard `house` owns, or −1. */
    public static int SideOf(long house)
    {
        for (var side = 0; side < SIDE_COUNT; side++) {
            if (Owned(house, Ty(side, SLOT_YARD)) != Refs.None || Owned(house, Ty(side, SLOT_MCV)) != Refs.None) {
                return side;
            }
        }
        return -1;
    }

    /** Claims every computer house with a base, once some exist. */
    public static void ClaimSeats()
    {
        var find = Query.Houses().Where(Prop.IsHuman, Op.Eq, 0);
        long after = 0;
        var allReadBack = true;
        while (true) {
            var page = find.Page(HOUSES, after);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                break;
            }
            var count = page.Count;
            var next = page.Next;
            for (var i = 0; i < count; i++) {
                long house = HOUSES[i];
                var taken = SeatCount();
                if (taken == MAX_SEATS || SeatOf(house) >= 0) {
                    continue;
                }
                // Civilian and neutral houses own neither an MCV nor a yard.
                var side = SideOf(house);
                if (side < 0) {
                    continue;
                }
                if (Sim.Set(house, Prop.ControlDomains, ALL_DOMAINS) != Vera20k.Status.Ok) {
                    allReadBack = false;
                    continue;
                }
                var held = GetOr(house, Prop.ControlDomains, 0);
                if (held != ALL_DOMAINS) {
                    allReadBack = false;
                    continue;
                }
                seatHouseOf[taken] = house;
                seatSideOf[taken] = side;
                seats = taken + 1;
                Sim.Log("ai-takeover: playing house " + GetOr(house, Prop.Index, -1).ToString() + " (" + SIDE_NAMES[side] + "), domains " + held.ToString());
            }
            if (next == 0) {
                break;
            }
            after = next;
        }
        if (SeatCount() == 0) {
            return;
        }
        // A player's house takes no claim.
        long human = Query.Houses().Where(Prop.IsHuman, Op.Eq, 1).First();
        var humanDeclined = false;
        if (human != Refs.None) {
            var status = Sim.Set(human, Prop.ControlDomains, ALL_DOMAINS);
            if (status == Vera20k.Status.Refused) {
                humanDeclined = true;
            }
            else {
                if (status == Vera20k.Status.Ok) {
                    // Not expected: give it back at once.
                    Sim.Set(human, Prop.ControlDomains, 0);
                    Sim.Log("ai-takeover: the human house took the claim");
                }
            }
        }
        if (allReadBack && humanDeclined) {
            Mark(MARK_CLAIM, "DEMO-OK claim");
        }
    }

    // ---------------------------------------------------------------- Triggers
    public static void MakeTriggers()
    {
        // `Commanded` is object-bound: bind the unit types the module orders.
        var commanded = Trigger.On(EventKind.Commanded).Enqueue(Dispatch.OnEvent(OnCommanded));
        var birth = Trigger.On(EventKind.Birth).Enqueue(Dispatch.OnEvent(OnBirth));
        for (var side = 0; side < SIDE_COUNT; side++) {
            for (var s = 0; s < 3; s++) {
                var slot = s == 0 ? SLOT_MCV : s == 1 ? SLOT_INFANTRY : SLOT_VEHICLE;
                var unit = Ty(side, slot);
                if (unit == Refs.None) {
                    continue;
                }
                commanded.Bind(unit);
                if (slot != SLOT_MCV) {
                    birth.Bind(unit);
                }
            }
        }
        var madeCommanded = commanded.Create() != Refs.None;
        var madeBirth = birth.Create() != Refs.None;
        var madeRefused = Trigger.On(EventKind.OrderRefused).Enqueue(Dispatch.OnEvent(OnNotCarriedOut)).Create() != Refs.None;
        if (!madeCommanded || !madeBirth || !madeRefused) {
            Sim.Log("ai-takeover: a trigger could not be made");
        }
    }

    /** A unit took an order. */
    public static void OnCommanded(EventRecord r)
    {
        var seat = SeatOfOwner(r.Subject);
        if (seat < 0) {
            return;
        }
        if (r.Value == (long)Command.AttackMove && attackFrame[seat] != 0) {
            Mark(MARK_ATTACK, "DEMO-OK attack");
        }
        else {
            if (r.Value == (long)Command.DeployMcv) {
                Mark(NOTE_DEPLOY_HEARD, "ai-takeover: the MCV took the deploy order");
            }
        }
    }

    /** An order of a claimed house was not carried out. */
    public static void OnNotCarriedOut(EventRecord r)
    {
        var seat = SeatOf(r.House);
        if (seat < 0) {
            return;
        }
        Mark(MARK_REJECTED, "DEMO-OK order-rejected");
        if (r.Value == (long)Command.PlaceReadyBuilding && r.Value2 == REASON_CANNOT_PLACE) {
            placeFails[seat] += 1;
            placingType[seat] = 0;
        }
        if (detailLines < MAX_DETAIL_LINES) {
            detailLines++;
            Sim.Log("ai-takeover: frame " + r.Frame.ToString() + " order " + r.Value.ToString() + " not carried out: " + ReasonName(r.Value2));
        }
    }

    /** A unit left a factory. */
    public static void OnBirth(EventRecord r)
    {
        var unit = r.Subject;
        var seat = SeatOfOwner(unit);
        if (seat < 0 || training[seat] == 0) {
            return;
        }
        var side = seatSideOf[seat];
        var kind = GetOr(unit, Prop.Type, 0);
        if (kind == Ty(side, SLOT_INFANTRY) || kind == Ty(side, SLOT_VEHICLE)) {
            Mark(MARK_TRAIN, "DEMO-OK train");
        }
    }

    /** `RefuseReason` names (appendix 8.3, enum 26). */
    public static string ReasonName(long reason)
    {
        switch ((int)reason)
        {
            case 1:
                return "gone";
            case 2:
                return "ignores orders";
            case 3:
                return "illegal target";
            case 4:
                return "prerequisite";
            case 5:
                return "cannot afford";
            case 6:
                return "queue full";
            case 7:
                return "cannot place";
            case 8:
                return "not ready";
            case 9:
                return "vetoed";
            case 10:
                return "rate limited";
            default:
                return "other";
        }
    }

    // ------------------------------------------------------------- The driver
    public static void Start()
    {
        ResolveTypes();
        MakeTriggers();
        ClaimSeats();
    }

    public static void Tick()
    {
        var now = (long)Sim.Frame();
        var count = SeatCount();
        if (count == 0) {
            // The houses may not hold their MCVs yet; look again for a while.
            if (now <= 300) {
                ClaimSeats();
            }
            else {
                Mark(NOTE_NO_SEAT, "ai-takeover: no computer house to play");
            }
            return;
        }
        long human = Query.Houses().Where(Prop.IsHuman, Op.Eq, 1).First();
        if (human != Refs.None && GetOr(human, Prop.IsDefeated, 0) != 0) {
            Mark(NOTE_PLAYER_DEFEATED, "ai-takeover: the player's house is defeated");
        }
        var visit = visits;
        visits = visit + 1;
        var seat = (int)(visit % (long)count);
        Drive(seat, now);
        if (now >= 900 && !idleChecked[seat]) {
            CheckNativeIdle(seat);
        }
        if (now % 600 == 0) {
            Status(seat, now);
        }
    }

    /** One visit of a claimed house. */
    public static void Drive(int seat, long now)
    {
        var house = seatHouseOf[seat];
        if (GetOr(house, Prop.IsDefeated, 1) != 0) {
            return;
        }
        var side = seatSideOf[seat];
        var yard = Owned(house, Ty(side, SLOT_YARD));
        if (yard == Refs.None) {
            Deploy(seat, house, side, now);
            return;
        }
        if (deployFrame[seat] != 0) {
            Mark(MARK_DEPLOY, "DEMO-OK deploy");
        }
        var yardCell = Sim.Get(yard, Prop.Cell);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        // An order it cannot carry out yet, on purpose: a tank before any war
        // factory. The execution step answers `OrderRefused` (Prerequisite).
        if (!provoked[seat] && !Standing(house, Ty(side, SLOT_BUILD + STEP_WAR_FACTORY))) {
            var tank = Ty(side, SLOT_VEHICLE);
            if (tank != Refs.None && House.Order(house, Vera20k.Order.QueueProduction(tank)) == Vera20k.Status.Ok) {
                provoked[seat] = true;
            }
        }
        Build(seat, house, side, yardCell);
        Train(seat, house, side);
        Attack(seat, house, side, now);
    }

    /** `v` clamped to a cell coordinate (Rust's `u16` saturating arithmetic). */
    public static int ClampCoord(int v)
    {
        return v < 0 ? 0 : v > 65535 ? 65535 : v;
    }

    /** Deploys the house's MCV, moving it a little when deploying keeps failing where it stands. */
    public static void Deploy(int seat, long house, int side, long now)
    {
        var mcv = Owned(house, Ty(side, SLOT_MCV));
        if (mcv == Refs.None) {
            return;
        }
        var last = deployFrame[seat];
        if (last != 0 && now - last < 60) {
            return;
        }
        var tries = deployTries[seat];
        deployTries[seat] = tries + 1;
        ONE_UNIT[0] = mcv;
        if (tries > 0 && tries % 3 == 0) {
            // Three tries where it stands: try a few cells away.
            var at = Sim.Get(mcv, Prop.Cell);
            if (Sim.LastStatus == Vera20k.Status.Ok) {
                var step = (int)(3 * (tries / 3));
                var to = (tries / 3) % 2 == 1 ? Cell.At(ClampCoord(Cell.X(at) + step), ClampCoord(Cell.Y(at) + step)) : Cell.At(ClampCoord(Cell.X(at) - step), ClampCoord(Cell.Y(at) - step));
                House.Order(house, Vera20k.Order.MoveTo(ONE_UNIT, to));
                deployFrame[seat] = Math.Max(now, 1);
                return;
            }
        }
        if (House.Order(house, Vera20k.Order.DeployMcv(ONE_UNIT)) == Vera20k.Status.Ok) {
            deployFrame[seat] = Math.Max(now, 1);
        }
    }

    /** The building factory: place what is ready, else start the next step of the build order the house does not own yet. */
    public static void Build(int seat, long house, int side, long yardCell)
    {
        var ready = GetOr(house, Prop.Factory_Building_Ready, 0);
        var queued = GetOr(house, Prop.Factory_Building_Queued, 0);
        if (ready != 0) {
            Mark(MARK_BUILD, "DEMO-OK build");
            long product = GetOr(house, Prop.Factory_Building_Type, 0);
            if (product != Refs.None) {
                Place(seat, house, product, yardCell);
            }
            return;
        }
        long placing = placingType[seat];
        if (placing != Refs.None) {
            long at = placingCell[seat];
            var placed = Query.Objects().OwnedBy(house).OfType(placing).Near(at, 6 * Cell.LeptonsPerCell).First();
            if (placed != Refs.None) {
                Mark(MARK_PLACE, "DEMO-OK place");
            }
            placingType[seat] = 0;
        }
        if (queued != 0) {
            return;
        }
        for (var step = 0; step < BUILD_STEPS; step++) {
            var building = Ty(side, SLOT_BUILD + step);
            if (building == Refs.None || Standing(house, building)) {
                continue;
            }
            House.Order(house, Vera20k.Order.QueueProduction(building));
            return;
        }
        Mark(MARK_BASE, "DEMO-OK base");
    }

    /** Places the finished `building` at a `Placeable` cell near the yard: about sqrt(`target`) cells out, further after each failed placement. */
    public static void Place(int seat, long house, long building, long yardCell)
    {
        var fails = Math.Min(placeFails[seat], 8);
        var target = 20 + 12 * fails;
        var find = Query.Cells().Near(yardCell, 12 * Cell.LeptonsPerCell).OfType(building).SeenBy(house).Where(Prop.Placeable, Op.Eq, 1);
        long after = 0;
        long best = Refs.None;
        long bestScore = long.MaxValue;
        for (var n = 0; n < 8; n++) {
            var page = find.Page(CELLS, after);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                break;
            }
            var count = page.Count;
            var next = page.Next;
            for (var i = 0; i < count; i++) {
                long cell = CELLS[i];
                var dx = (long)Cell.X(cell) - (long)Cell.X(yardCell);
                var dy = (long)Cell.Y(cell) - (long)Cell.Y(yardCell);
                var score = Math.Abs(dx * dx + dy * dy - target);
                if (score < bestScore) {
                    best = cell;
                    bestScore = score;
                }
            }
            if (next == 0) {
                break;
            }
            after = next;
        }
        if (best == Refs.None) {
            Mark(NOTE_NO_CELL, "ai-takeover: no cell to place a building yet");
            return;
        }
        if (House.Order(house, Vera20k.Order.PlaceReadyBuilding(building, best)) == Vera20k.Status.Ok) {
            placingType[seat] = building;
            placingCell[seat] = best;
        }
    }

    /** Infantry from the barracks, tanks from the war factory; a ready unit is let out when it is still waiting on the next visit. */
    public static void Train(int seat, long house, int side)
    {
        for (var line = 0; line < 2; line++) {
            var infantry = line == 0;
            var step = infantry ? STEP_BARRACKS : STEP_WAR_FACTORY;
            var slot = infantry ? SLOT_INFANTRY : SLOT_VEHICLE;
            var kind = infantry ? KIND_INFANTRY : KIND_VEHICLE;
            var queuedProp = infantry ? Prop.Factory_Infantry_Queued : Prop.Factory_Vehicle_Queued;
            var readyProp = infantry ? Prop.Factory_Infantry_Ready : Prop.Factory_Vehicle_Ready;
            long depth = infantry ? 2 : 1;
            if (!Standing(house, Ty(side, SLOT_BUILD + step))) {
                continue;
            }
            var ready = GetOr(house, readyProp, 0) != 0;
            var wasReady = infantry ? infantryReady[seat] : vehicleReady[seat];
            var nowReady = ready;
            if (ready && wasReady) {
                House.Order(house, Vera20k.Order.TakeProduct(kind));
                nowReady = false;
            }
            if (infantry) {
                infantryReady[seat] = nowReady;
            }
            else {
                vehicleReady[seat] = nowReady;
            }
            var queued = GetOr(house, queuedProp, 0);
            var trained = training[seat];
            var unit = Ty(side, slot);
            if (queued < depth && trained < MAX_TRAINED && unit != Refs.None && House.Order(house, Vera20k.Order.QueueProduction(unit)) == Vera20k.Status.Ok) {
                training[seat] = trained + 1;
            }
        }
    }

    /** Sends the army at the human player's base once the war factory stands and the army is large enough, and again every `ATTACK_EVERY` frames. */
    public static void Attack(int seat, long house, int side, long now)
    {
        var last = attackFrame[seat];
        if (last != 0 && now - last < ATTACK_EVERY) {
            return;
        }
        if (!Standing(house, Ty(side, SLOT_BUILD + STEP_WAR_FACTORY))) {
            return;
        }
        var len = Collect(house, Ty(side, SLOT_INFANTRY), 0);
        len = Collect(house, Ty(side, SLOT_VEHICLE), len);
        if (len < ATTACK_SIZE) {
            return;
        }
        var target = EnemyBase();
        if (target == Refs.None) {
            return;
        }
        if (House.Order(house, Vera20k.Order.AttackMove(ArmyOf(len), target)) == Vera20k.Status.Ok) {
            if (last == 0) {
                Sim.Log("ai-takeover: attack-move with " + len.ToString() + " units to " + Cell.X(target).ToString() + "," + Cell.Y(target).ToString());
            }
            attackFrame[seat] = Math.Max(now, 1);
        }
    }

    /** Evidence that the native AI stood down: every building the house owns is its yard or a step of the module's build order. */
    public static void CheckNativeIdle(int seat)
    {
        var house = seatHouseOf[seat];
        var side = seatSideOf[seat];
        if (Owned(house, Ty(side, SLOT_YARD)) == Refs.None) {
            return;
        }
        idleChecked[seat] = true;
        var find = Query.Objects().OwnedBy(house).Where(Prop.Category, Op.Eq, (long)Category.Building);
        long after = 0;
        var buildings = 0;
        var foreign = 0;
        while (true) {
            var page = find.Page(BUILDINGS, after);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                return;
            }
            var count = page.Count;
            var next = page.Next;
            for (var i = 0; i < count; i++) {
                buildings++;
                var kind = GetOr(BUILDINGS[i], Prop.Type, 0);
                var ordered = kind == Ty(side, SLOT_YARD);
                for (var step = 0; step < BUILD_STEPS; step++) {
                    if (kind == Ty(side, SLOT_BUILD + step)) {
                        ordered = true;
                    }
                }
                if (!ordered) {
                    foreign++;
                }
            }
            if (next == 0) {
                break;
            }
            after = next;
        }
        if (foreign == 0 && buildings > 0) {
            Mark(MARK_IDLE, "DEMO-OK native-idle");
        }
        else {
            if (foreign > 0) {
                Mark(NOTE_NATIVE_BUILT, "ai-takeover: the house owns a building the module did not order");
            }
        }
    }

    public static void Status(int seat, long now)
    {
        var house = seatHouseOf[seat];
        var side = seatSideOf[seat];
        var page = Query.Objects().OwnedBy(house).Where(Prop.Category, Op.Eq, (long)Category.Building).Page(BUILDINGS, 0);
        long built = Sim.LastStatus == Vera20k.Status.Ok ? (long)page.Count : -1;
        var len = Collect(house, Ty(side, SLOT_INFANTRY), 0);
        len = Collect(house, Ty(side, SLOT_VEHICLE), len);
        Sim.Log("ai-takeover: frame " + now.ToString() + " seat " + seat.ToString() + " buildings " + built.ToString() + " army " + len.ToString() + " credits " + GetOr(house, Prop.Money, -1).ToString());
    }

    public static void Initialize()
    {
    }
}
