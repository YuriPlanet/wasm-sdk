using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.ControlBench.Simulation.BenchModule;
using static Examples.ControlBench.Simulation.FinaleModule;

namespace Examples.ControlBench.Simulation;

internal static class MovementModule
{
    /** Every mark this area reaches in the bench's scene. */
    public static string[] MARKS = ["movement.ProductionAllowed", "movement.ProductionQueued", "movement.CommandAllowed", "movement.DestinationSet", "movement.HarvestCell", "movement.DeployAllowed", "movement.DeployInfantry", "movement.DeployMcv", "movement.BirthYard", "movement.BirthSurvivor", "movement.IdleMission", "movement.MissionStep", "movement.MoveFrame", "movement.PathFound", "movement.ApproachPoint", "movement.Push", "movement.SetFacing"];

    /** `RefuseReason` `Vetoed` (appendix 8.3, enum 26). */
    public static long VETOED = 9;

    /** A finished state machine. */
    public static long DONE = 99;

    // ----------------------------------------------------------------- State
    public static long openAt = 0;

    // MoveFrame, then Push and SetFacing, on one tank.
    public static long tMf = 0;

    public static long trMf = 0;

    public static long mf = 0;

    public static long mfX = 0;

    public static long mfY = 0;

    public static long mfTries = 0;

    public static long pu = 0;

    public static long puAt = 0;

    public static long puX = 0;

    public static long puY = 0;

    public static long puDx = 0;

    public static long puDy = 0;

    public static long sf = 0;

    public static long sfAt = 0;

    public static long sfTo = 0;

    // PathFound.
    public static long tPf = 0;

    public static long pf = 0;

    public static long pfAt = 0;

    public static long pfStart = 0;

    public static long pfGoal = 0;

    public static long pfSide = 1;

    public static long pfTries = 0;

    // IdleMission.
    public static long tIm = 0;

    public static long im = 0;

    public static long imAt = 0;

    public static long imGoal = 0;

    public static long imExpect = 0;

    public static long imHome = 0;

    public static long imTry = 0;

    // MissionStep.
    public static long tMs = 0;

    public static long ms = 0;

    public static long msAt = 0;

    public static long msDest = 0;

    // ApproachPoint: a player tank attacks a computer GI (weapons off, asleep)
    // seven cells away, inside its sight and out of its range.
    public static long tAp2 = 0;

    public static long ap2Target = 0;

    public static long ap2 = 0;

    public static long ap2At = 0;

    public static long ap2Cell = 0;

    public static long ap2Seen = 0;

    // The MoveFrame observer (never answers).
    public static long trObs = 0;

    // CommandAllowed, then DestinationSet, on one computer-house miner.
    public static long uCmd = 0;

    public static long ca = 0;

    public static long caAt = 0;

    public static long caVeto = 0;

    public static long caAllow = 0;

    public static long caTries = 0;

    public static long ds = 0;

    public static long dsAt = 0;

    public static long dsSeen = 0;

    public static long dsNative = 0;

    public static long cmdNative = 0;

    public static long cmdModule = 0;

    // HarvestCell, on the computer house's own harvesters.
    public static long hc = 0;

    public static long hcAt = 0;

    public static long hcUnit = 0;

    public static long hcCell = 0;

    public static long hcSeen = 0;

    public static long hcOther = 0;

    public static long hcBound = 0;

    public static long hcTries = 0;

    // DeployAllowed on a Siege Chopper.
    public static long uDeploy = 0;

    public static long trDa = 0;

    public static long trDeployed = 0;

    public static long da = 0;

    public static long daAt = 0;

    public static long daKind = 0;

    public static long daAllow = 0;

    public static long daBecame = 0;

    // DeployInfantry: a standing computer GI.
    public static long uGi = 0;

    public static long trGiDa = 0;

    public static long trGiDeployed = 0;

    public static long gi = 0;

    public static long giAt = 0;

    public static long giAsked = 0;

    public static long giAllow = 0;

    public static long giDeployed = 0;

    // DeployMcv and BirthYard: a computer MCV in the computer's base.
    public static long uMcv = 0;

    public static long trMcvDa = 0;

    public static long trMcvDeployed = 0;

    public static long trBirthYard = 0;

    public static long mc = 0;

    public static long mcAt = 0;

    public static long mcAfter = 0;

    public static long mcBuilding = 0;

    public static long mcRuns = 0;

    public static long mcTries = 0;

    public static long mcAsked = 0;

    public static long mcAllow = 0;

    public static long mcYard = 0;

    public static long mcBorn = 0;

    public static long mcClaim = 0;

    // BirthSurvivor: a destroyed player power plant.
    public static long uPlant = 0;

    public static long trBirthSurvivor = 0;

    public static long sv = 0;

    public static long svAt = 0;

    public static long svTries = 0;

    public static long svSeen = 0;

    public static long svWarhead = 0;

    // ProductionQueued, then ProductionAllowed, on the computer house's own
    // production.
    public static long trPa = 0;

    public static long trPq = 0;

    public static long trPq2 = 0;

    public static long prodType = -1;

    public static long pq = 0;

    public static long pqAt = 0;

    public static long pqNo = 0;

    public static long pqYes = 0;

    public static long pqCount = 0;

    public static long pa = 0;

    public static long paAt = 0;

    public static long paNo = 0;

    public static long paNative = 0;

    public static long paYes = 0;

    public static long paType = -1;

    public static long paCandidate = 0;

    public static long paClaim = 0;

    /** The latest `OrderRefused` reason for the queued type, plus one (0 none). */
    public static long paRefused = 0;

    // Buffers, made once: decision handlers allocate nothing.
    public static long[] ONE_UNIT = new long[1];

    public static int[] ROUTE = new int[8];

    public static long[] ORE_CELLS = new long[32];

    /** The `HarvestCell` handler's search; `near` moves its centre each time. */
    public static Query ORE_FIND = Query.Cells().Where(Prop.Ore, Op.Gt, 0);

    public static long[] BUILDINGS = new long[48];

    public static long[] SPOTS = new long[16];

    public static long[] COUNTED = new long[64];

    // --------------------------------------------------------------- Helpers
    public static long CellOf(long unit)
    {
        var cell = Sim.Get(unit, Prop.Cell);
        return Sim.LastStatus == Vera20k.Status.Ok ? cell : Refs.None;
    }

    /** Chebyshev distance in cells. */
    public static int Dist(long a, long b)
    {
        return Math.Max(Math.Abs(Cell.X(a) - Cell.X(b)), Math.Abs(Cell.Y(a) - Cell.Y(b)));
    }

    public static bool Passable(long cell)
    {
        var v = Sim.Get(cell, Prop.Passable_Track);
        return Sim.LastStatus == Vera20k.Status.Ok && v != 0;
    }

    /** `cell`'s height, or −1 when it does not read (heights are never negative). */
    public static long HeightOf(long cell)
    {
        var h = Sim.Get(cell, Prop.Height);
        return Sim.LastStatus == Vera20k.Status.Ok ? h : -1;
    }

    /** The first of the `dx, dy` pairs `offsets` from `from` a tracked unit may drive on, else the first. */
    public static long Pick(long from, int[] offsets)
    {
        for (var i = 0; i + 1 < offsets.Length; i += 2) {
            var cell = Offset(from, offsets[i], offsets[i + 1]);
            if (Passable(cell)) {
                return cell;
            }
        }
        return Offset(from, offsets[0], offsets[1]);
    }

    /** One unit, for an order (the array is shared). */
    public static long[] Units(long unit)
    {
        ONE_UNIT[0] = unit;
        return ONE_UNIT;
    }

    /** A trigger's handle when `done` (or `decideSync`) answered `Ok`, 0 otherwise (as the Rust `map_or(0, ..)`). */
    public static long Made(long trigger)
    {
        return Sim.LastStatus == Vera20k.Status.Ok ? trigger : 0;
    }

    /** Disables trigger `t` when it is not 0; returns the new handle (0). */
    public static long Disabled(long t)
    {
        if (t != 0) {
            TriggerRef.SetEnabled(t, false);
        }
        return 0;
    }

    /** The current frame (this file's `frame` is the area hook). */
    public static long Tick()
    {
        return (long)Sim.Frame();
    }

    public static bool GiveOrder(Order order)
    {
        return House.Order(Enemy(), order) == Vera20k.Status.Ok;
    }

    // ------------------------------------------------------------------ Hooks
    /** `vera_init`. */
    public static void Init()
    {
    }

    /** `on_scenario_start`. */
    public static void Start()
    {
    }

    public static int[] PICK_IM = [0, 3, 3, 0, 0, -3, -3, 0];

    public static int[] PICK_MS = [3, -2, 3, 2, -3, 2, -3, -2];

    public static int[] PICK_AP = [0, -2, 2, -2, -2, -2, 2, 0, -2, 0];

    public static int[] PICK_NATIVE = [3, 0, -3, 0];

    public static int[] PICK_MODULE = [0, 4, 0, -4];

    public static string[] HARVESTERS = [UnitNames.WarMiner, UnitNames.ChronoMiner, UnitNames.SlaveMiner];

    /** The frame the arena opens: the houses and the arena are known. */
    public static void Open()
    {
        openAt = Tick();
        var a = Arena(MOVEMENT);
        var me = Player();
        var them = Enemy();
        // The player's tanks, west half of the arena.
        tMf = Spawn(Offset(a, -6, -6), UnitNames.GrizzlyTank, me);
        if (tMf != Refs.None) {
            trMf = Made(Trigger.On(EventKind.MoveFrame).Bind(tMf).Decide(Dispatch.OnDecision(DecideMoveFrame)).Create());
        }
        tPf = Spawn(Offset(a, -2, -6), UnitNames.GrizzlyTank, me);
        if (tPf != Refs.None) {
            var at = CellOf(tPf);
            pfStart = at;
            pfGoal = Offset(at, 0, 4);
            var side = 1;
            for (var s = 1; s >= -1; s -= 2) {
                if (Passable(Offset(at, s, 1)) && Passable(Offset(at, s, 2)) && Passable(Offset(at, s, 3))) {
                    side = s;
                    break;
                }
            }
            pfSide = (long)side;
            Trigger.On(EventKind.PathFound).Bind(tPf).Decide(Dispatch.OnDecision(DecidePath)).Create();
        }
        tIm = Spawn(Offset(a, -6, -1), UnitNames.GrizzlyTank, me);
        if (tIm != Refs.None) {
            imGoal = Pick(CellOf(tIm), PICK_IM);
            Trigger.On(EventKind.IdleMission).Bind(tIm).Decide(Dispatch.OnDecision(DecideIdle)).Create();
        }
        tMs = Spawn(Offset(a, -6, 4), UnitNames.GrizzlyTank, me);
        if (tMs != Refs.None) {
            msDest = Pick(CellOf(tMs), PICK_MS);
            Trigger.On(EventKind.MissionStep).Bind(tMs).Decide(Dispatch.OnDecision(DecideStep)).Create();
        }
        tAp2 = Spawn(Offset(a, 3, 7), UnitNames.GrizzlyTank, me);
        if (tAp2 != Refs.None) {
            var at = CellOf(tAp2);
            ap2Target = Spawn(Offset(at, 0, 7), UnitNames.GI, them);
            if (ap2Target != Refs.None) {
                Modifier.OverrideWith(ap2Target, Prop.DisableWeapons, 1, -1);
                Actions.SetMission(ap2Target, Mission.Sleep, Refs.None);
                ap2Cell = Pick(at, PICK_AP);
                Trigger.On(EventKind.ApproachPoint).Bind(tAp2).Decide(Dispatch.OnDecision(DecideApproach)).Create();
                Observe(tAp2);
            }
        }
        // The computer house's objects, east half (unarmed or weapons off).
        uCmd = Spawn(Offset(a, 7, -6), UnitNames.ChronoMiner, them);
        if (uCmd != Refs.None) {
            var at = CellOf(uCmd);
            cmdNative = Pick(at, PICK_NATIVE);
            cmdModule = Pick(at, PICK_MODULE);
            Trigger.On(EventKind.CommandAllowed).Bind(uCmd).Decide(Dispatch.OnDecision(DecideCommand)).Create();
            Trigger.On(EventKind.DestinationSet).Bind(uCmd).Decide(Dispatch.OnDecision(DecideDestination)).Create();
            Observe(uCmd);
            Trigger.On(EventKind.Commanded).Bind(uCmd).Enqueue(Dispatch.OnEvent(OnCommanded)).Create();
        }
        Trigger.On(EventKind.OrderRefused).Enqueue(Dispatch.OnEvent(OrderRefused)).Create();
        // The computer house's own production and harvesters.
        ProductionOpen();
        var harvest = Trigger.On(EventKind.HarvestCell);
        for (var i = 0; i < HARVESTERS.Length; i++) {
            var ty = Rules.TechnoType(HARVESTERS[i]);
            if (ty != Refs.None) {
                harvest.Bind(ty);
            }
        }
        harvest.Decide(Dispatch.OnDecision(DecideHarvest)).Create();
    }

    /** Every later frame. */
    public static void Frame(int at)
    {
        var now = (long)at;
        var since = now - openAt;
        MoveFrame(since);
        PushAndFacing(now);
        PathFound(now, since);
        IdleMission(now, since);
        MissionStep(now, since);
        ApproachPointPlayer(now, since);
        CommandAllowed(now, since);
        DestinationSet(now);
        HarvestCell(now, since);
        DeployAllowed(now, since);
        DeployInfantry(now, since);
        DeployMcv(now, since);
        BirthSurvivor(now, since);
        Production(now, since);
    }

    // ------------------------------------------- MoveFrame, Push, SetFacing
    public static void MoveFrame(long since)
    {
        if (mf == 0) {
            if (since >= 10 && Alive(tMf)) {
                mf = 1;
            }
        }
        else {
            if (mf == 1 || mf == 2) {
                if (since > 600) {
                    mf = DONE;
                }
            }
            else {
                if (mf == DONE) {
                    trMf = Disabled(trMf);
                }
            }
        }
    }

    /** A 16-lepton step of the resting tank; the next request's position must be the old one plus the step (one retry the other way). */
    public static void DecideMoveFrame(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        if (d.Event.Subject != tMf) {
            return;
        }
        var x = (long)d.Event.X;
        var y = (long)d.Event.Y;
        if (mf == 1) {
            if ((d.Event.Value == 1)) {
                return;
            }
            long dx = mfTries == 0 ? 16 : -16;
            if (Decision.StepBy(ref d, (int)dx, 0)) {
                mfX = x + dx;
                mfY = y;
                mf = 2;
            }
        }
        else {
            if (mf == 2) {
                if (x == mfX && y == mfY) {
                    Mark("movement.MoveFrame");
                    mf = DONE;
                }
                else {
                    if (mfTries == 0) {
                        mfTries = 1;
                        mf = 1;
                    }
                    else {
                        BenchFail("movement.MoveFrame", "the step did not land");
                        mf = DONE;
                    }
                }
            }
        }
    }

    public static int[] DIRS = [1, 0, -1, 0, 0, 1, 0, -1];

    public static void PushAndFacing(long now)
    {
        var tank = tMf;
        if (pu == 0 && mf == DONE) {
            if (!Alive(tank)) {
                pu = DONE;
                return;
            }
            var at = CellOf(tank);
            var dirX = 1;
            var dirY = 0;
            for (var i = 0; i < DIRS.Length; i += 2) {
                var dx = DIRS[i];
                var dy = DIRS[i + 1];
                if (Passable(Offset(at, dx, dy)) && Passable(Offset(at, dx * 2, dy * 2)) && Passable(Offset(at, dx * 3, dy * 3))) {
                    dirX = dx;
                    dirY = dy;
                    break;
                }
            }
            var x = Sim.Get(tank, Prop.X);
            var xOk = Sim.LastStatus == Vera20k.Status.Ok;
            var y = Sim.Get(tank, Prop.Y);
            if (!xOk || Sim.LastStatus != Vera20k.Status.Ok) {
                pu = DONE;
                return;
            }
            if (Actions.Push(tank, Offset(at, dirX * 3, dirY * 3), 128, 4) == Vera20k.Status.Ok) {
                puX = x;
                puY = y;
                puDx = (long)dirX;
                puDy = (long)dirY;
                puAt = now;
                pu = 1;
            }
            else {
                BenchFail("movement.Push", "Push answered an error");
                pu = DONE;
            }
        }
        else {
            if (pu == 1 && now >= puAt + 12) {
                var x = Sim.Get(tank, Prop.X);
                var xOk = Sim.LastStatus == Vera20k.Status.Ok;
                var y = Sim.Get(tank, Prop.Y);
                if (!xOk || Sim.LastStatus != Vera20k.Status.Ok) {
                    pu = DONE;
                    return;
                }
                var moved = (x - puX) * puDx + (y - puY) * puDy;
                if (moved >= 96) {
                    Mark("movement.Push");
                }
                else {
                    BenchFail("movement.Push", "the tank did not move");
                }
                pu = DONE;
            }
        }
        if (sf == 0 && pu == DONE) {
            var facing = Sim.Get(tank, Prop.Facing);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                sf = DONE;
                return;
            }
            var to = (facing + 64) & 255;
            if (Actions.SetFacing(tank, (int)to) == Vera20k.Status.Ok) {
                sfTo = to;
                sfAt = now;
                sf = 1;
            }
            else {
                BenchFail("movement.SetFacing", "SetFacing answered an error");
                sf = DONE;
            }
        }
        else {
            if (sf == 1) {
                var f = Sim.Get(tank, Prop.Facing);
                long off = 128;
                if (Sim.LastStatus == Vera20k.Status.Ok) {
                    off = (((f - sfTo) % 256) + 256) % 256;
                }
                if (Math.Min(off, 256 - off) <= 3) {
                    Mark("movement.SetFacing");
                    sf = DONE;
                }
                else {
                    if (now > sfAt + 120) {
                        BenchFail("movement.SetFacing", "the body did not turn");
                        sf = DONE;
                    }
                }
            }
        }
    }

    // ------------------------------------------------------------- PathFound
    /**
     * Orders the tank four cells south; the first search answers no route (it
     * must stay in its cell), the next one a detour a column to the side (it
     * must drive through it).
     */
    public static void PathFound(long now, long since)
    {
        var tank = tPf;
        if (pf != DONE && pf != 0 && !Alive(tank)) {
            pf = DONE;
            return;
        }
        if (pf == 0) {
            if (since >= 10 && Alive(tank)) {
                if (Actions.SetMission(tank, Mission.Move, pfGoal) == Vera20k.Status.Ok) {
                    pfAt = now;
                    pf = 1;
                }
                else {
                    pf = DONE;
                }
            }
        }
        else {
            if (pf == 1 || pf == 3) {
                if (now > pfAt + 200) {
                    pfTries++;
                    if (pfTries > 2 || Actions.SetMission(tank, Mission.Move, pfGoal) != Vera20k.Status.Ok) {
                        pf = DONE;
                    }
                    pfAt = now;
                }
            }
            else {
                if (pf == 2) {
                    if (now >= pfAt + 25) {
                        if (CellOf(tank) != pfStart) {
                            BenchFail("movement.PathFound", "the tank left its cell without a route");
                            pf = DONE;
                        }
                        else {
                            if (Actions.SetMission(tank, Mission.Move, pfGoal) == Vera20k.Status.Ok) {
                                pfAt = now;
                                pf = 3;
                            }
                            else {
                                pf = DONE;
                            }
                        }
                    }
                }
                else {
                    if (pf == 4) {
                        var at = CellOf(tank);
                        var side = Cell.X(at) - Cell.X(pfStart);
                        var down = Cell.Y(at) - Cell.Y(pfStart);
                        if ((long)side == pfSide && down >= 1 && down <= 3) {
                            Mark("movement.PathFound");
                            pf = DONE;
                        }
                        else {
                            if (now > pfAt + 300) {
                                BenchFail("movement.PathFound", "the tank did not drive the module route");
                                pf = DONE;
                            }
                        }
                    }
                }
            }
        }
    }

    /** Floor division by the width of a cell of a lepton coordinate. */
    public static int CellCoord(int v)
    {
        return v >= 0 ? v / Cell.LeptonsPerCell : -((-v + Cell.LeptonsPerCell - 1) / Cell.LeptonsPerCell);
    }

    public static void DecidePath(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        if (d.Event.Subject != tPf) {
            return;
        }
        if (pf == 1) {
            Decision.NoRoute(ref d);
            pfAt = Tick();
            pf = 2;
        }
        else {
            if (pf == 2) {
                Decision.NoRoute(ref d);
            }
            else {
                if (pf == 3) {
                    var cx = CellCoord(d.Event.X);
                    var cy = CellCoord(d.Event.Y);
                    if (cx != Cell.X(pfStart) || cy != Cell.Y(pfStart)) {
                        return;
                    }
                    var s = (int)pfSide;
                    ROUTE[0] = cx + s;
                    ROUTE[1] = cy + 1;
                    ROUTE[2] = cx + s;
                    ROUTE[3] = cy + 2;
                    ROUTE[4] = cx + s;
                    ROUTE[5] = cy + 3;
                    ROUTE[6] = cx;
                    ROUTE[7] = cy + 4;
                    if (Decision.SetCells(ref d, ROUTE)) {
                        pfAt = Tick();
                        pf = 4;
                    }
                }
            }
        }
    }

    // ---------------------------------------------------------- IdleMission
    /**
     * Moves the tank three cells; every idle request after the order is
     * answered (attempt 0: Guard and Area Guard swapped; attempt 1, back home:
     * Sleep), and the answer must become its mission.
     */
    public static void IdleMission(long now, long since)
    {
        var tank = tIm;
        if (im == 0) {
            if (since >= 12 && Alive(tank)) {
                imHome = CellOf(tank);
                im = 1;
                imAt = now;
                if (Actions.SetMission(tank, Mission.Move, imGoal) != Vera20k.Status.Ok) {
                    im = DONE;
                }
            }
        }
        else {
            if (im == 1) {
                if (now > imAt + 400) {
                    im = DONE;
                }
            }
            else {
                if (im == 2) {
                    var mission = Sim.Get(tank, Prop.Mission);
                    if (Sim.LastStatus != Vera20k.Status.Ok) {
                        mission = -1;
                    }
                    if (mission == imExpect) {
                        Mark("movement.IdleMission");
                        im = DONE;
                    }
                    else {
                        if (now > imAt + 300) {
                            if (imTry == 0) {
                                imTry = 1;
                                imAt = now;
                                im = 1;
                                if (Actions.SetMission(tank, Mission.Move, imHome) != Vera20k.Status.Ok) {
                                    im = DONE;
                                }
                            }
                            else {
                                BenchFail("movement.IdleMission", "the unit kept another mission");
                                im = DONE;
                            }
                        }
                    }
                }
            }
        }
    }

    public static void DecideIdle(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        if (d.Event.Subject != tIm || (im != 1 && im != 2)) {
            return;
        }
        if (im == 1) {
            var native = d.Native;
            long answer;
            if (imTry == 1) {
                answer = (long)Mission.Sleep;
            }
            else {
                if (native == (long)Mission.AreaGuard) {
                    answer = (long)Mission.Guard;
                }
                else {
                    answer = (long)Mission.AreaGuard;
                }
            }
            imExpect = answer;
            imAt = Tick();
            im = 2;
        }
        Decision.Set(ref d, imExpect);
    }

    // ---------------------------------------------------------- MissionStep
    /** A guarding tank: the first Guard-family body's outcome gets the module's destination, where the tank must arrive. */
    public static void MissionStep(long now, long since)
    {
        var tank = tMs;
        if (ms == 0) {
            if (since >= 12 && Alive(tank)) {
                ms = 1;
                msAt = now;
                if (Actions.SetMission(tank, Mission.Guard, Refs.None) != Vera20k.Status.Ok) {
                    ms = DONE;
                }
            }
        }
        else {
            if (ms == 1) {
                if (now > msAt + 300) {
                    ms = DONE;
                }
            }
            else {
                if (ms == 2) {
                    if (Dist(CellOf(tank), msDest) <= 1) {
                        Mark("movement.MissionStep");
                        ms = DONE;
                    }
                    else {
                        if (now > msAt + 300) {
                            BenchFail("movement.MissionStep", "the tank did not reach the module cell");
                            ms = DONE;
                        }
                    }
                }
            }
        }
    }

    public static void DecideStep(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        if (d.Event.Subject != tMs || ms != 1) {
            return;
        }
        var m = d.Event.Value;
        if (m != 1 && m != 5 && m != 6 && m != 11 && m != 15) {
            return;
        }
        if (!Decision.MissionOutcome(ref d).IsValid) {
            BenchFail("movement.MissionStep", "no result area");
            ms = DONE;
            return;
        }
        if (Decision.SetDestination(ref d, msDest)) {
            msAt = Tick();
            ms = 2;
        }
    }

    // -------------------------------------------------------- ApproachPoint
    /**
     * A player tank ordered (`SetMission` Attack) onto a sleeping computer GI
     * (weapons off) seven cells away: every approach answers a cell two cells
     * north, which must become its NavCom (seen by the observer) or where it
     * arrives.
     */
    public static void ApproachPointPlayer(long now, long since)
    {
        var tank = tAp2;
        var target = ap2Target;
        if (ap2 == 0) {
            if (since >= 15) {
                if (!Alive(tank) || !Alive(target)) {
                    ap2 = DONE;
                }
                else {
                    if (Actions.SetMissionOn(tank, Mission.Attack, target) == Vera20k.Status.Ok) {
                        ap2At = now;
                        ap2 = 1;
                    }
                    else {
                        Ap2Finish();
                    }
                }
            }
        }
        else {
            if (ap2 == 1) {
                if (now > ap2At + 300) {
                    Ap2Finish();
                }
            }
            else {
                if (ap2 == 2) {
                    if (ap2Seen == 1 || Dist(CellOf(tank), ap2Cell) <= 1) {
                        Mark("movement.ApproachPoint");
                        Ap2Finish();
                    }
                    else {
                        if (now > ap2At + 300) {
                            BenchFail("movement.ApproachPoint", "the tank did not head for the module cell");
                            Ap2Finish();
                        }
                    }
                }
            }
        }
    }

    public static void Ap2Finish()
    {
        if (Alive(tAp2)) {
            Actions.SetMission(tAp2, Mission.Guard, Refs.None);
        }
        if (Alive(ap2Target)) {
            Actions.Remove(ap2Target);
        }
        ap2 = DONE;
    }

    public static void DecideApproach(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        if (d.Event.Subject == tAp2 && (ap2 == 1 || ap2 == 2)) {
            if (d.Event.Other != ap2Target || d.Event.Cell == Refs.None) {
                BenchFail("movement.ApproachPoint", "the request named another target");
            }
            Decision.SetCell(ref d, ap2Cell);
            if (ap2 == 1) {
                ap2At = Tick();
                ap2 = 2;
            }
        }
    }

    // ------------------------------------------------- the MoveFrame observer
    /**
     * Binds the observer (a `MoveFrame` decider that never answers) to `unit`:
     * its requests carry the unit's NavCom, the effect of a `DestinationSet`,
     * `ApproachPoint` or `HarvestCell` answer.
     */
    public static void Observe(long unit)
    {
        if (trObs == 0) {
            trObs = Made(Trigger.On(EventKind.MoveFrame).Bind(unit).Decide(Dispatch.OnDecision(DecideObserve)).Create());
        }
        else {
            TriggerRef.Bind(trObs, unit);
        }
    }

    public static void DecideObserve(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        var unit = d.Event.Subject;
        var navcom = d.Event.Cell;
        if (unit == uCmd && ds == 2) {
            if (navcom == cmdModule) {
                dsSeen = 1;
            }
            else {
                if (navcom == cmdNative) {
                    dsNative = 1;
                }
            }
        }
        if (unit == tAp2 && ap2 == 2 && navcom == ap2Cell) {
            ap2Seen = 1;
        }
        if (unit == hcUnit && hc == 2) {
            if (navcom == hcCell) {
                hcSeen = 1;
            }
            else {
                if (navcom != Refs.None) {
                    hcOther = 1;
                }
            }
        }
    }

    // ---------------------------------------- CommandAllowed, DestinationSet
    /** A Move order is vetoed (its `OrderRefused` must say `Vetoed`), then a Guard order is allowed (its `Commanded` must come). */
    public static void CommandAllowed(long now, long since)
    {
        var miner = uCmd;
        if (ca == 0) {
            if (since >= 5 && Alive(miner)) {
                ca = 1;
                caAt = now;
                if (!GiveOrder(Vera20k.Order.MoveTo(Units(miner), cmdNative))) {
                    ca = DONE;
                }
            }
        }
        else {
            if (ca == 1) {
                if (now > caAt + 60) {
                    caTries++;
                    caVeto = 0;
                    caAt = now;
                    if (caTries > 3 || !Alive(miner) || !GiveOrder(Vera20k.Order.MoveTo(Units(miner), cmdNative))) {
                        ca = DONE;
                    }
                }
            }
            else {
                if (ca == 2) {
                    ca = 3;
                    caAt = now;
                    if (!GiveOrder(Vera20k.Order.Guard(Units(miner), Refs.None))) {
                        ca = DONE;
                    }
                }
                else {
                    if (ca == 3) {
                        if (now > caAt + 60) {
                            ca = DONE;
                        }
                    }
                }
            }
        }
    }

    public static void DecideCommand(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        if (d.Event.Subject != uCmd) {
            return;
        }
        var command = d.Event.Value;
        if (ca == 1 && command == (int)Command.Move) {
            Decision.Set(ref d, 0);
            caVeto = 1;
        }
        else {
            if (ca == 3 && command == (int)Command.Guard) {
                Decision.Set(ref d, 1);
                caAllow = 1;
            }
        }
    }

    public static void OnCommanded(EventRecord record)
    {
        if (FinaleStarted()) {
            return;
        }
        if (record.Subject == uCmd && record.Value == (long)Command.Guard && ca == 3 && caAllow == 1) {
            Mark("movement.CommandAllowed");
            ca = DONE;
        }
    }

    /**
     * After the commands: a Move order to one cell (three cells from where the
     * miner now stands) whose destination the module replaces with another;
     * the observer must see that cell as its NavCom (or it arrives).
     */
    public static void DestinationSet(long now)
    {
        var miner = uCmd;
        if (ds == 0) {
            if (ca == DONE) {
                if (!Alive(miner)) {
                    ds = DONE;
                    return;
                }
                // The miner may have driven off to harvest meanwhile.
                var at = CellOf(miner);
                cmdNative = Pick(at, PICK_NATIVE);
                cmdModule = Pick(at, PICK_MODULE);
                if (!GiveOrder(Vera20k.Order.MoveTo(Units(miner), cmdNative))) {
                    ds = DONE;
                    return;
                }
                dsAt = now;
                ds = 1;
            }
        }
        else {
            if (ds == 1) {
                if (now > dsAt + 200) {
                    ds = DONE;
                }
            }
            else {
                if (ds == 2) {
                    if (dsSeen == 1 || Dist(CellOf(miner), cmdModule) <= 1) {
                        Mark("movement.DestinationSet");
                        ds = DONE;
                    }
                    else {
                        if (now > dsAt + 150 || !Alive(miner)) {
                            if (dsNative == 1) {
                                BenchFail("movement.DestinationSet", "the native destination stayed");
                            }
                            ds = DONE;
                        }
                    }
                }
            }
        }
    }

    public static void DecideDestination(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        if (d.Event.Subject != uCmd || (ds != 1 && ds != 2)) {
            return;
        }
        if (d.Event.Cell == cmdNative) {
            Decision.Set(ref d, cmdModule);
            if (ds == 1) {
                dsAt = Tick();
                ds = 2;
            }
        }
    }

    // ----------------------------------------------------------- HarvestCell
    /**
     * Answered scans tried before giving up. The scans come when a computer
     * harvester looks for ore (the first one after ~1900 frames in the bench's
     * scene), so the area waits for them for the whole run.
     */
    public static long HC_MAX_TRIES = 12;

    /**
     * The computer house's own harvesters: one scan is answered with another
     * ore cell of the field, which the observer must see as the harvester's
     * NavCom (or it arrives). Up to `HC_MAX_TRIES` tries.
     */
    public static void HarvestCell(long now, long since)
    {
        if (hc == 0) {
            if (since >= 3) {
                hc = 1;
                hcAt = now;
            }
        }
        else {
            if (hc == 2) {
                var harvester = hcUnit;
                if (hcBound != harvester) {
                    Observe(harvester);
                    hcBound = harvester;
                }
                if (hcSeen == 1 || Dist(CellOf(harvester), hcCell) <= 1) {
                    Mark("movement.HarvestCell");
                    hc = DONE;
                }
                else {
                    if (now > hcAt + 300 || !Alive(harvester)) {
                        hcTries++;
                        if (hcTries < HC_MAX_TRIES) {
                            hcAt = now;
                            hc = 1;
                        }
                        else {
                            if (hcOther == 1) {
                                BenchFail("movement.HarvestCell", "the harvester headed for another cell");
                            }
                            hc = DONE;
                        }
                    }
                }
            }
        }
    }

    public static void DecideHarvest(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        if (hc != 1) {
            return;
        }
        var harvester = d.Event.Subject;
        var owner = Sim.Get(harvester, Prop.Owner);
        if (Sim.LastStatus != Vera20k.Status.Ok || owner != Enemy()) {
            return;
        }
        var scanned = d.Event.Cell;
        if (scanned == Refs.None) {
            return;
        }
        var page = ORE_FIND.Near(scanned, 5 * Cell.LeptonsPerCell).Page(ORE_CELLS, 0);
        var count = Sim.LastStatus == Vera20k.Status.Ok ? page.Count : 0;
        // The farthest ore cell at least two cells out (the first of equals).
        long far = Refs.None;
        var farDist = -1;
        for (var i = 0; i < count; i++) {
            var c = ORE_CELLS[i];
            var dd = Dist(c, scanned);
            if (dd >= 2 && dd >= farDist) {
                // `max_by_key` keeps the last of equal maxima.
                far = c;
                farDist = dd;
            }
        }
        if (far == Refs.None) {
            return;
        }
        Decision.Set(ref d, far);
        hcUnit = harvester;
        hcCell = far;
        hcSeen = 0;
        hcOther = 0;
        hcAt = Tick();
        hc = 2;
    }

    // --------------------------------------------------------- DeployAllowed
    /**
     * The deployers tried in turn: a Siege Chopper (a simple deployer, asked
     * in its Unload mission). An MCV has its own scene in the computer's base.
     */
    public static string[] DEPLOYERS = [UnitNames.SiegeChopper];

    /** A cell whose 5x5 block around it is level and passable, near `center`. */
    public static long FlatSpot(long center)
    {
        for (var ring = 0; ring <= 3; ring++) {
            for (var dy = -ring; dy <= ring; dy++) {
                for (var dx = -ring; dx <= ring; dx++) {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != ring) {
                        continue;
                    }
                    var spot = Offset(center, dx, dy);
                    var level = HeightOf(spot);
                    if (level < 0) {
                        continue;
                    }
                    var flat = true;
                    for (var y = -2; y <= 2 && flat; y++) {
                        for (var x = -2; x <= 2; x++) {
                            var cell = Offset(spot, x, y);
                            if (HeightOf(cell) != level || !Passable(cell)) {
                                flat = false;
                                break;
                            }
                        }
                    }
                    if (flat) {
                        return spot;
                    }
                }
            }
        }
        return center;
    }

    /** Spawns deployer `daKind` for the computer house and binds the deploy triggers to it; false when none is left. */
    public static bool NextDeployer()
    {
        while (daKind < (long)DEPLOYERS.Length) {
            var spot = FlatSpot(Offset(Arena(MOVEMENT), 7, 4));
            var unit = Spawn(spot, DEPLOYERS[(int)daKind], Enemy());
            if (unit != Refs.None) {
                uDeploy = unit;
                Modifier.OverrideWith(unit, Prop.DisableWeapons, 1, -1);
                if (trDa == 0) {
                    trDa = Made(Trigger.On(EventKind.DeployAllowed).Bind(unit).Decide(Dispatch.OnDecision(DecideDeploy)).Create());
                    trDeployed = Made(Trigger.On(EventKind.Deployed).Bind(unit).Enqueue(Dispatch.OnEvent(OnDeployed)).Create());
                }
                else {
                    TriggerRef.Bind(trDa, unit);
                    TriggerRef.Bind(trDeployed, unit);
                }
                return true;
            }
            daKind++;
        }
        return false;
    }

    public static bool OrderDeploy(long unit)
    {
        return GiveOrder(Vera20k.Order.DeployMcv(Units(unit)));
    }

    /** The deploy is vetoed (no `Deployed` may follow), then allowed (the `Deployed` must come); a deployer never asked gives way to the next. */
    public static void DeployAllowed(long now, long since)
    {
        var unit = uDeploy;
        if (da == 0) {
            if (since >= 20) {
                if (!NextDeployer()) {
                    da = DONE;
                    return;
                }
                da = 5;
                daAt = now;
            }
        }
        else {
            if (da == 5) {
                // Let it settle (a chopper lands) before the order.
                if (now >= daAt + 15) {
                    da = 1;
                    daAt = now;
                    OrderDeploy(unit);
                }
            }
            else {
                if (da == 1) {
                    if (now > daAt + 150) {
                        if (Alive(unit)) {
                            Actions.Remove(unit);
                        }
                        daKind++;
                        da = 0;
                    }
                }
                else {
                    if (da == 2) {
                        if (now >= daAt + 30) {
                            da = 3;
                            daAt = now;
                            if (!Alive(unit) || !OrderDeploy(unit)) {
                                da = DONE;
                            }
                        }
                    }
                    else {
                        if (da == 3) {
                            if (now > daAt + 200) {
                                da = 4;
                            }
                        }
                        else {
                            if (da == 4) {
                                // Leave nothing of the computer's next to the player's start.
                                var became = daBecame;
                                if (became != Refs.None && Alive(became)) {
                                    Actions.Remove(became);
                                }
                                if (Alive(unit)) {
                                    Actions.Remove(unit);
                                }
                                da = DONE;
                            }
                        }
                    }
                }
            }
        }
    }

    public static void DecideDeploy(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        if (d.Event.Subject != uDeploy) {
            return;
        }
        if (da == 1) {
            Decision.Set(ref d, 0);
            daAt = Tick();
            da = 2;
        }
        else {
            if (da == 3) {
                Decision.Set(ref d, 1);
                daAllow = 1;
            }
        }
    }

    public static void OnDeployed(EventRecord record)
    {
        if (FinaleStarted()) {
            return;
        }
        if (record.Subject != uDeploy || record.Value != 1) {
            return;
        }
        if (da == 2) {
            BenchFail("movement.DeployAllowed", "deployed after the veto");
            da = DONE;
        }
        else {
            if (da == 3 && daAllow == 1) {
                Mark("movement.DeployAllowed");
                daBecame = record.Other;
                da = 4;
            }
        }
    }

    // -------------------------------------------------------- DeployInfantry
    /**
     * A standing computer GI (weapons off, far from the player's tanks) is
     * ordered to deploy (`ToggleInfantryDeploy`, its Unload mission): the
     * deploy is refused (it must be asked, and the GI must stay standing),
     * then allowed (its `Deployed` must come and `Deployed` read 1).
     */
    public static void DeployInfantry(long now, long since)
    {
        var unit = uGi;
        if (gi == 0) {
            if (since >= 30) {
                var made_ = Spawn(Offset(Arena(MOVEMENT), 10, -1), UnitNames.GI, Enemy());
                if (made_ == Refs.None) {
                    gi = DONE;
                    return;
                }
                uGi = made_;
                Modifier.OverrideWith(made_, Prop.DisableWeapons, 1, -1);
                trGiDa = Made(Trigger.On(EventKind.DeployAllowed).Bind(made_).Decide(Dispatch.OnDecision(DecideGiDeploy)).Create());
                trGiDeployed = Made(Trigger.On(EventKind.Deployed).Bind(made_).Enqueue(Dispatch.OnEvent(OnGiDeployed)).Create());
                giAt = now;
                gi = 1;
            }
        }
        else {
            if (gi == 1) {
                if (now >= giAt + 10) {
                    giAt = now;
                    gi = 2;
                    if (!OrderInfantryDeploy(unit)) {
                        GiFinish();
                    }
                }
            }
            else {
                if (gi == 2) {
                    if (now >= giAt + 60) {
                        if (giAsked == 1) {
                            var deployed = Sim.Get(unit, Prop.Deployed);
                            if (Sim.LastStatus != Vera20k.Status.Ok || deployed != 0) {
                                BenchFail("movement.DeployInfantry", "the GI deployed after the veto");
                                GiFinish();
                                return;
                            }
                            giAt = now;
                            gi = 3;
                            if (!Alive(unit) || !OrderInfantryDeploy(unit)) {
                                GiFinish();
                            }
                        }
                        else {
                            if (now > giAt + 200 || !Alive(unit)) {
                                GiFinish();
                            }
                        }
                    }
                }
                else {
                    if (gi == 3) {
                        var deployed = Sim.Get(unit, Prop.Deployed);
                        var deployedOk = Sim.LastStatus == Vera20k.Status.Ok && deployed == 1;
                        if (giDeployed == 1 && giAllow == 1 && deployedOk) {
                            Mark("movement.DeployInfantry");
                            Mark("movement.DeployAllowed");
                            GiFinish();
                        }
                        else {
                            if (now > giAt + 300 || !Alive(unit)) {
                                GiFinish();
                            }
                        }
                    }
                }
            }
        }
    }

    public static bool OrderInfantryDeploy(long unit)
    {
        return GiveOrder(new Order(Command.ToggleInfantryDeploy, 0, 0, Units(unit)));
    }

    public static void GiFinish()
    {
        if (Alive(uGi)) {
            Actions.Remove(uGi);
        }
        trGiDa = Disabled(trGiDa);
        trGiDeployed = Disabled(trGiDeployed);
        gi = DONE;
    }

    public static void DecideGiDeploy(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        if (d.Event.Subject != uGi) {
            return;
        }
        if (gi == 1 || gi == 2) {
            Decision.Set(ref d, 0);
            giAsked = 1;
        }
        else {
            if (gi == 3) {
                Decision.Set(ref d, 1);
                giAllow = 1;
            }
        }
    }

    public static void OnGiDeployed(EventRecord record)
    {
        if (FinaleStarted()) {
            return;
        }
        if (record.Subject != uGi || record.Value != 1) {
            return;
        }
        if (gi == 1 || gi == 2) {
            BenchFail("movement.DeployInfantry", "deployed after the veto");
            GiFinish();
        }
        else {
            if (gi == 3) {
                giDeployed = 1;
            }
        }
    }

    // ------------------------------------------------- DeployMcv, BirthYard
    /** The frame after the arena opened when the MCV scene starts even with `HarvestCell` still pending. */
    public static long MCV_LATEST = 2500;

    /** The MCVs tried, with the yard each deploys into. */
    public static string[] MCV_NAMES = [UnitNames.AlliedMcv, UnitNames.SovietMcv];

    public static string[] YARD_NAMES = [BuildingNames.AlliedConstructionYard, BuildingNames.SovietConstructionYard];

    /**
     * One page of `Placeable` cells for `yard` in the 15x15 block around the
     * computer's building number `mcBuilding`, from `mcAfter` on; the first
     * whose 4x4 foundation is level takes `mcv` on its yard's deploy cell (one
     * cell in from the corner). A building whose block is scanned moves the
     * search to the next one; after the last, a round ends (`mcTries`). The
     * MCV, or `NO_HANDLE`.
     */
    public static long PlaceMcv(long mcv, long yard)
    {
        var page = Query.Objects().OwnedBy(Enemy()).Where(Prop.Category, Op.Eq, (long)Category.Building).Page(BUILDINGS, 0);
        var count = Sim.LastStatus == Vera20k.Status.Ok ? page.Count : 0;
        var index = (int)mcBuilding;
        if (index >= count) {
            mcBuilding = 0;
            mcAfter = 0;
            mcTries++;
            return Refs.None;
        }
        var baseCell = Sim.Get(BUILDINGS[index], Prop.Cell);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            mcBuilding++;
            return Refs.None;
        }
        var spots = Query.Cells().Within(Offset(baseCell, -7, -7), 15, 15).OfType(yard).SeenBy(Enemy()).Where(Prop.Placeable, Op.Eq, 1).Page(SPOTS, mcAfter);
        var found = 0;
        long next = 0;
        if (Sim.LastStatus == Vera20k.Status.Ok) {
            found = spots.Count;
            next = spots.Next;
        }
        mcAfter = next;
        if (next == 0) {
            mcBuilding++;
        }
        for (var i = 0; i < found; i++) {
            var corner = SPOTS[i];
            var level = HeightOf(corner);
            if (level < 0) {
                continue;
            }
            var levelGround = true;
            for (var y = 0; y < 4 && levelGround; y++) {
                for (var x = 0; x < 4; x++) {
                    if (HeightOf(Offset(corner, x, y)) != level) {
                        levelGround = false;
                        break;
                    }
                }
            }
            if (!levelGround) {
                continue;
            }
            var at = Offset(corner, 1, 1);
            var unit = Actions.CreateObject(at, mcv, Enemy());
            if (unit != Refs.None && Sim.LastStatus == Vera20k.Status.Ok) {
                if (CellOf(unit) == at) {
                    return unit;
                }
                Actions.Remove(unit);
            }
        }
        return Refs.None;
    }

    /** Spawns the first known MCV on a placeable spot and binds its triggers; false while none is found yet. */
    public static bool NextMcv()
    {
        long mcv = Refs.None;
        long yard = Refs.None;
        for (var i = 0; i < MCV_NAMES.Length; i++) {
            var m = Rules.TechnoType(MCV_NAMES[i]);
            if (m == Refs.None) {
                continue;
            }
            var y = Rules.TechnoType(YARD_NAMES[i]);
            if (y == Refs.None) {
                continue;
            }
            mcv = m;
            yard = y;
            break;
        }
        if (mcv == Refs.None) {
            return false;
        }
        var unit = PlaceMcv(mcv, yard);
        if (unit == Refs.None) {
            return false;
        }
        uMcv = unit;
        trMcvDa = Made(Trigger.On(EventKind.DeployAllowed).Bind(unit).Decide(Dispatch.OnDecision(DecideMcvDeploy)).Create());
        trMcvDeployed = Made(Trigger.On(EventKind.Deployed).Bind(unit).Enqueue(Dispatch.OnEvent(OnMcvDeployed)).Create());
        trBirthYard = Made(Trigger.On(EventKind.Birth).Bind(yard).Enqueue(Dispatch.OnEvent(OnYardBorn)).Create());
        return true;
    }

    /** The `Forces` claim on the computer house (`Domain` bit 1). */
    public static long FORCES = 2;

    public static void ClaimForces(bool on)
    {
        var them = Enemy();
        var held = Sim.Get(them, Prop.ControlDomains);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            held = 0;
        }
        var want = on ? held | FORCES : held & ~FORCES;
        if (Sim.Set(them, Prop.ControlDomains, want) == Vera20k.Status.Ok) {
            mcClaim = on ? 1 : 0;
        }
    }

    /**
     * The MCV's deploy is refused (it must be asked, no `Deployed` may come),
     * then allowed under a `Forces` claim: `Deployed` (`other` the yard) and
     * the yard's `Birth` (`other` the MCV) must come.
     */
    public static void DeployMcv(long now, long since)
    {
        var mcv = uMcv;
        if (mc == 0) {
            // After `HarvestCell` (or late in the run).
            if (since >= 40 && now >= mcAt && (hc == DONE || since >= MCV_LATEST)) {
                var rounds = mcTries;
                if (NextMcv()) {
                    mcAt = now;
                    mc = 1;
                }
                else {
                    if (mcTries >= 3) {
                        mc = DONE;
                    }
                    else {
                        if (mcTries > rounds) {
                            // Every building's block scanned without a spot: again a little later.
                            mcAt = now + 60;
                        }
                    }
                }
            }
        }
        else {
            if (mc == 1) {
                if (now >= mcAt + 15) {
                    mcAt = now;
                    mc = 2;
                    if (!OrderDeploy(mcv)) {
                        McvRetry(now);
                    }
                }
            }
            else {
                if (mc == 2) {
                    if (now >= mcAt + 90) {
                        if (mcAsked == 1 && Alive(mcv)) {
                            ClaimForces(true);
                            mcAt = now;
                            mc = 3;
                            if (!OrderDeploy(mcv)) {
                                McvRetry(now);
                            }
                        }
                        else {
                            if (now > mcAt + 300 || !Alive(mcv)) {
                                McvRetry(now);
                            }
                        }
                    }
                }
                else {
                    if (mc == 3) {
                        var yard = mcYard;
                        if (yard != 0 && mcBorn != 0) {
                            if (mcAllow == 1) {
                                Mark("movement.DeployMcv");
                                Mark("movement.DeployAllowed");
                            }
                            if (mcBorn == yard) {
                                Mark("movement.BirthYard");
                            }
                            else {
                                BenchFail("movement.BirthYard", "the Birth named another yard");
                            }
                            McvFinish();
                        }
                        else {
                            if (now > mcAt + 300) {
                                McvRetry(now);
                            }
                        }
                    }
                }
            }
        }
    }

    /** A scene that stopped short: it starts again on a new spot, three runs at most. */
    public static void McvRetry(long now)
    {
        McvCleanup();
        mcRuns++;
        if (mcRuns >= 3) {
            mc = DONE;
            return;
        }
        mcAsked = 0;
        mcAllow = 0;
        mcYard = 0;
        mcBorn = 0;
        mcTries = 0;
        mcAt = now + 30;
        mc = 0;
    }

    public static void McvFinish()
    {
        McvCleanup();
        mc = DONE;
    }

    public static void McvCleanup()
    {
        if (mcClaim == 1) {
            ClaimForces(false);
        }
        if (mcYard != 0 && Alive(mcYard)) {
            Actions.Remove(mcYard);
        }
        if (uMcv != 0 && Alive(uMcv)) {
            Actions.Remove(uMcv);
        }
        trMcvDa = Disabled(trMcvDa);
        trMcvDeployed = Disabled(trMcvDeployed);
        trBirthYard = Disabled(trBirthYard);
    }

    public static void DecideMcvDeploy(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        if (d.Event.Subject != uMcv) {
            return;
        }
        if (mc == 1 || mc == 2) {
            Decision.Set(ref d, 0);
            mcAsked = 1;
        }
        else {
            if (mc == 3) {
                Decision.Set(ref d, 1);
                mcAllow = 1;
            }
        }
    }

    public static void OnMcvDeployed(EventRecord record)
    {
        if (FinaleStarted()) {
            return;
        }
        if (record.Subject != uMcv || record.Value != 1) {
            return;
        }
        if (mc == 1 || mc == 2) {
            BenchFail("movement.DeployMcv", "deployed after the veto");
            mcYard = record.Other;
            McvFinish();
        }
        else {
            if (mc == 3) {
                if (record.Other != Refs.None) {
                    mcYard = record.Other;
                }
                else {
                    BenchFail("movement.DeployMcv", "Deployed named no yard");
                    McvFinish();
                }
            }
        }
    }

    public static void OnYardBorn(EventRecord record)
    {
        if (FinaleStarted()) {
            return;
        }
        if (record.Other == uMcv && mc == 3) {
            mcBorn = record.Subject;
        }
    }

    // --------------------------------------------------------- BirthSurvivor
    /** The crew types a power plant's survivors can be: its survivors' `Birth` binds them. */
    public static string[] CREW = [UnitNames.GI, UnitNames.Conscript, UnitNames.Initiate];

    /** Warheads tried in turn until one destroys a plant. */
    public static string[] WARHEADS = [WarheadNames.Super, WarheadNames.ArmorPiercing, WarheadNames.HighExplosive];

    public static string[] PLANTS = [BuildingNames.AlliedPowerPlant, BuildingNames.TeslaReactor];

    /**
     * A player power plant in the arena, destroyed with defenses read: one of
     * its survivors' `Birth` must name the plant as `other` and the player as
     * the survivor's owner. Up to eight plants; every survivor is removed.
     */
    public static void BirthSurvivor(long now, long since)
    {
        if (sv == 0) {
            if (since >= 600) {
                var trigger = Trigger.On(EventKind.Birth);
                for (var i = 0; i < CREW.Length; i++) {
                    var ty = Rules.TechnoType(CREW[i]);
                    if (ty != Refs.None) {
                        trigger.Bind(ty);
                    }
                }
                trBirthSurvivor = Made(trigger.Enqueue(Dispatch.OnEvent(OnSurvivorBorn)).Create());
                sv = trBirthSurvivor == 0 ? DONE : 1;
            }
        }
        else {
            if (sv == 1) {
                var at = Offset(Arena(MOVEMENT), 4, 1);
                long warhead = Refs.None;
                if (svWarhead < (long)WARHEADS.Length) {
                    warhead = Rules.Warhead(WARHEADS[(int)svWarhead]);
                }
                if (warhead == Refs.None) {
                    if (svWarhead < (long)WARHEADS.Length) {
                        svWarhead++;
                    }
                    else {
                        SvFinish();
                    }
                    return;
                }
                long plant = Refs.None;
                for (var i = 0; i < PLANTS.Length; i++) {
                    plant = Spawn(at, PLANTS[i], Player());
                    if (plant != Refs.None) {
                        uPlant = plant;
                        break;
                    }
                }
                if (plant == Refs.None) {
                    SvFinish();
                    return;
                }
                svAt = now;
                sv = 2;
                var hit = Actions.Damage(plant, 100000, warhead) == Vera20k.Status.Ok;
                var health = Sim.Get(plant, Prop.Health);
                if (!hit || (Sim.LastStatus == Vera20k.Status.Ok && health > 0)) {
                    // This warhead does not kill a plant: the next one.
                    Actions.Remove(plant);
                    svWarhead++;
                    sv = 1;
                }
            }
            else {
                if (sv == 2) {
                    if (svSeen == 1) {
                        Mark("movement.BirthSurvivor");
                        svAt = now;
                        sv = 3;
                    }
                    else {
                        if (now > svAt + 90) {
                            if (Alive(uPlant)) {
                                Actions.Remove(uPlant);
                            }
                            svTries++;
                            if (svTries < 8) {
                                sv = 1;
                            }
                            else {
                                SvFinish();
                            }
                        }
                    }
                }
                else {
                    if (sv == 3) {
                        // The other survivors' `Birth` records remove them meanwhile.
                        if (now > svAt + 60) {
                            SvFinish();
                        }
                    }
                }
            }
        }
    }

    public static void SvFinish()
    {
        trBirthSurvivor = Disabled(trBirthSurvivor);
        sv = DONE;
    }

    public static void OnSurvivorBorn(EventRecord record)
    {
        if (FinaleStarted()) {
            return;
        }
        var plant = uPlant;
        if (plant == 0 || record.Other != plant) {
            return;
        }
        var survivor = record.Subject;
        var owner = Sim.Get(survivor, Prop.Owner);
        if (Sim.LastStatus == Vera20k.Status.Ok && owner == Player()) {
            svSeen = 1;
        }
        else {
            BenchFail("movement.BirthSurvivor", "the survivor has another owner");
        }
        if (Alive(survivor)) {
            Actions.Remove(survivor);
        }
    }

    // ------------------------------------- ProductionAllowed, ProductionQueued
    /** The types the computer house builds (Soviet, and Allied in case), for `ProductionQueued`. */
    public static string[] PROD_TYPES = [BuildingNames.TeslaReactor, BuildingNames.SovietOreRefinery, BuildingNames.SovietBarracks, BuildingNames.SovietWarFactory, BuildingNames.SovietRadar, BuildingNames.SentryGun, UnitNames.RhinoTank, UnitNames.WarMiner, BuildingNames.AlliedPowerPlant, BuildingNames.AlliedOreRefinery, BuildingNames.AlliedBarracks, BuildingNames.AlliedWarFactory, BuildingNames.Pillbox, UnitNames.FlakTrack, UnitNames.Conscript, UnitNames.GI];

    /** The `ProductionQueued` deciders on every known type of `PROD_TYPES`, eight bindings each. */
    public static void ProductionOpen()
    {
        var first = Trigger.On(EventKind.ProductionQueued);
        var second = Trigger.On(EventKind.ProductionQueued);
        for (var slot = 0; slot < PROD_TYPES.Length; slot++) {
            var ty = Rules.TechnoType(PROD_TYPES[slot]);
            if (ty == Refs.None) {
                continue;
            }
            if (slot / 8 == 0) {
                first.Bind(ty);
            }
            else {
                second.Bind(ty);
            }
        }
        trPq = Made(first.Decide(Dispatch.OnDecision(DecideProductionQueued)).Create());
        trPq2 = Made(second.Decide(Dispatch.OnDecision(DecideProductionQueued)).Create());
    }

    /** The computer house's objects of type `ty` (at most 64 counted). */
    public static long CountOf(long ty)
    {
        var page = Query.Objects().OfType(ty).OwnedBy(Enemy()).Page(COUNTED, 0);
        return Sim.LastStatus == Vera20k.Status.Ok ? (long)page.Count : 0;
    }

    /**
     * `ProductionQueued` first: the first type the computer's factory starts
     * is refused until it asks again (nothing started), then allowed (one more
     * must be built). `ProductionAllowed` follows it.
     */
    public static void Production(long now, long since)
    {
        // Money early, so the computer's factories keep starting things.
        if (since == 5) {
            Actions.AddMoney(Enemy(), 10000);
        }
        ProductionAllowed(now, since);
        var ty = Types.Make(NameKind.TechnoType, (int)prodType);
        if (pq == 0) {
            if (pqNo >= 1 && pqAt == 0) {
                Actions.AddMoney(Enemy(), 5000);
                pqAt = now;
            }
            else {
                if (pqNo >= 2) {
                    pqCount = CountOf(ty);
                    pqAt = now;
                    pq = 1;
                }
                else {
                    if (pqAt > 0 && now > pqAt + 1500) {
                        pq = DONE;
                    }
                }
            }
        }
        else {
            if (pq == 1) {
                var count = CountOf(ty);
                if (pqYes >= 1 && count > pqCount) {
                    Mark("movement.ProductionQueued");
                    pq = DONE;
                }
                else {
                    if (now > pqAt + 2000) {
                        pq = DONE;
                    }
                }
            }
        }
        if (pq == DONE && pa == DONE) {
            trPq = Disabled(trPq);
            trPq2 = Disabled(trPq2);
        }
    }

    /** The types `ProductionAllowed` queues, with their factory's `Type` and `Progress`: Soviet, which the computer house builds. */
    public static string[] PA_NAMES = [UnitNames.Conscript, UnitNames.RhinoTank, BuildingNames.TeslaReactor];

    public static Prop[] PA_TYPE_PROPS = [Prop.Factory_Infantry_Type, Prop.Factory_Vehicle_Type, Prop.Factory_Building_Type];

    public static Prop[] PA_PROGRESS_PROPS = [Prop.Factory_Infantry_Progress, Prop.Factory_Vehicle_Progress, Prop.Factory_Building_Progress];

    /** The `Production` bit of `ControlDomains` (RFC 0001 6i). */
    public static long PRODUCTION = 1;

    /** `RefuseReason` `Prerequisite` (appendix 8.3, enum 26). */
    public static long PREREQUISITE = 4;

    /** Frames each phase of a candidate is watched. */
    public static long PA_WATCH = 60;

    public static void ClaimProduction(bool on)
    {
        var them = Enemy();
        var held = Sim.Get(them, Prop.ControlDomains);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            held = 0;
        }
        var want = on ? held | PRODUCTION : held & ~PRODUCTION;
        if (Sim.Set(them, Prop.ControlDomains, want) == Vera20k.Status.Ok) {
            paClaim = on ? 1 : 0;
        }
    }

    public static bool Queue(long ty)
    {
        return GiveOrder(Vera20k.Order.QueueProduction(ty));
    }

    /** A reading of the computer house, 0 when it does not read. */
    public static long Reads(Prop prop)
    {
        var v = Sim.Get(Enemy(), prop);
        return Sim.LastStatus == Vera20k.Status.Ok ? v : 0;
    }

    /**
     * Forbid, queue (nothing under way), allow back, queue (under way). A
     * candidate that does not get through gives way to the next; the claim
     * goes once the last is done.
     */
    public static void ProductionAllowed(long now, long since)
    {
        if (paCandidate >= (long)PA_NAMES.Length) {
            if (pa != DONE) {
                PaEnd();
            }
            return;
        }
        var index = (int)paCandidate;
        var kind = Rules.TechnoType(PA_NAMES[index]);
        var tyProp = PA_TYPE_PROPS[index];
        var progress = PA_PROGRESS_PROPS[index];
        if (pa == 0) {
            // After the scenes on the computer's own AI, or late.
            if ((pq == DONE && hc == DONE && mc == DONE) || since >= 3200) {
                if (kind == Refs.None) {
                    PaNext();
                    return;
                }
                // The AI's own build of it would read the same.
                if (Reads(tyProp) == kind) {
                    PaNext();
                    return;
                }
                if (paClaim == 0) {
                    ClaimProduction(true);
                    Actions.AddMoney(Enemy(), 5000);
                }
                paType = (long)Types.Id(kind);
                trPa = Made(Trigger.On(EventKind.ProductionAllowed).Bind(kind).Decide(Dispatch.OnDecision(DecideProductionAllowed)).Create());
                paAt = now;
                pa = 1;
            }
        }
        else {
            if (pa == 1) {
                // Forbidden at a step: queue it.
                if (paNo >= 1) {
                    paRefused = 0;
                    paAt = now;
                    pa = 2;
                    if (kind == Refs.None || !Queue(kind)) {
                        PaNext();
                    }
                }
                else {
                    if (now > paAt + PA_WATCH) {
                        PaNext();
                    }
                }
            }
            else {
                if (pa == 2) {
                    if (kind == Refs.None) {
                        PaNext();
                        return;
                    }
                    if (Reads(tyProp) == kind) {
                        BenchFail("movement.ProductionAllowed", "a forbidden type got under way");
                        PaEnd();
                        return;
                    }
                    var refused = paRefused - 1;
                    if (refused >= 0 && refused != PREREQUISITE) {
                        PaNext();
                        return;
                    }
                    if (now >= paAt + PA_WATCH) {
                        paAt = now;
                        pa = 3;
                    }
                }
                else {
                    if (pa == 3) {
                        // Allowed back at a step (its native answer, which must be 1): queue it again.
                        if (paYes >= 1) {
                            if (paNative == 0) {
                                PaNext();
                                return;
                            }
                            paRefused = 0;
                            paAt = now;
                            pa = 4;
                            if (kind == Refs.None || !Queue(kind)) {
                                PaNext();
                            }
                        }
                        else {
                            if (now > paAt + PA_WATCH) {
                                PaNext();
                            }
                        }
                    }
                    else {
                        if (pa == 4) {
                            if (kind == Refs.None) {
                                PaNext();
                                return;
                            }
                            if (Reads(tyProp) == kind && Reads(progress) >= 1) {
                                Mark("movement.ProductionAllowed");
                                GiveOrder(Vera20k.Order.CancelProduction(kind));
                                PaEnd();
                            }
                            else {
                                if (paRefused != 0 || now > paAt + PA_WATCH) {
                                    PaNext();
                                }
                            }
                        }
                    }
                }
            }
        }
    }

    /** The next candidate: this one's decider goes. */
    public static void PaNext()
    {
        trPa = Disabled(trPa);
        paNo = 0;
        paNative = 0;
        paYes = 0;
        paRefused = 0;
        paType = -1;
        paCandidate++;
        pa = 0;
    }

    public static void PaEnd()
    {
        trPa = Disabled(trPa);
        paType = -1;
        if (paClaim == 1) {
            ClaimProduction(false);
        }
        pa = DONE;
    }

    public static void DecideProductionAllowed(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        if (d.Event.House != Enemy() || (long)Types.Id(d.Event.Id) != paType) {
            return;
        }
        if (pa == 1 || pa == 2) {
            Decision.Set(ref d, 0);
            paNo++;
        }
        else {
            if (pa == 3 || pa == 4) {
                var native = d.Native;
                Decision.Set(ref d, native);
                paYes++;
                paNative = native;
            }
        }
    }

    public static void DecideProductionQueued(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        if (d.Event.House != Enemy()) {
            return;
        }
        var ty = (long)Types.Id(d.Event.Id);
        if (pq == 0) {
            if (prodType < 0) {
                prodType = ty;
            }
            if (ty == prodType) {
                Decision.Set(ref d, 0);
                pqNo++;
                return;
            }
        }
        if (pq == 1 && ty == prodType) {
            Decision.Set(ref d, 1);
            pqYes++;
        }
    }

    /** `OrderRefused` (global): the command check above. */
    public static void OrderRefused(EventRecord record)
    {
        if (FinaleStarted()) {
            return;
        }
        if (record.Subject == uCmd && record.Subject != Refs.None && ca == 1 && caVeto == 1 && record.Value == (long)Command.Move && record.Value2 == VETOED) {
            ca = 2;
            return;
        }
        if (record.Value == (long)Command.QueueProduction && (long)record.Id == paType && (pa == 2 || pa == 4)) {
            paRefused = record.Value2 + 1;
        }
    }

    public static void Initialize()
    {
    }
}
