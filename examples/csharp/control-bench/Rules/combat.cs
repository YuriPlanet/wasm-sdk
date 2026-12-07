using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.ControlBench.Simulation.BenchModule;
using static Examples.ControlBench.Simulation.FinaleModule;

namespace Examples.ControlBench.Simulation;

internal static class CombatModule
{
    /** Every mark this area reaches in the bench's scene. */
    public static string[] MARKS = ["combat.take_damage", "combat.take_damage_event", "combat.damage_incoming", "combat.fatal", "combat.fire", "combat.fire_allowed", "combat.retaliate", "combat.launch", "combat.projectile_frame", "combat.crush"];

    // -------------------------------------------------------------- Triggers
    // Indices of the Rust keys 300..310.
    public static int TD_DECIDE = 0;

    public static int TD_EVENT = 1;

    public static int INCOMING = 2;

    public static int FATAL = 3;

    public static int FIRE = 4;

    public static int FIRE_ALLOWED = 5;

    public static int RETALIATE = 6;

    public static int LAUNCH = 7;

    public static int PFRAME = 8;

    public static int CRUSH = 9;

    public static int CRUSHED = 10;

    public static long[] TRIGGERS = new long[11];

    public static void Make(int key, long t)
    {
        // `made` reads the status `done` or `decideSync` left: call it first.
        if (Made(t)) {
            TRIGGERS[key] = t;
        }
        else {
            BenchFail("combat.triggers", "trigger_create failed");
        }
    }

    // ----------------------------------------------------------------- Units
    /** What a slot's unit gets once spawned. */
    public static int NONE = 0;

    /** Weapons off. */
    public static int DISARMED = 1;

    /** Weapons off and asleep: a target. */
    public static int TARGET = 2;

    /** Sticky: holds its place, keeps its weapon and retaliates. */
    public static int HOLD = 3;

    public static int T1 = 0;

    public static int SF = 1;

    public static int SL = 2;

    public static int SP = 3;

    public static int SA = 4;

    public static int T2 = 5;

    public static int SDI = 6;

    public static int VR = 7;

    public static int AR = 8;

    public static int CT = 9;

    public static int I1 = 10;

    public static int I2 = 11;

    public static int UNITS = 12;

    public static string[] SLOT_ID = [UnitNames.RhinoTank, UnitNames.GrizzlyTank, UnitNames.GrizzlyTank, UnitNames.GrizzlyTank, UnitNames.RhinoTank, UnitNames.RhinoTank, UnitNames.GrizzlyTank, UnitNames.Conscript, UnitNames.RhinoTank, UnitNames.GrizzlyTank, UnitNames.GI, UnitNames.GI];

    public static bool[] SLOT_ENEMY = [true, false, false, false, false, true, false, true, false, false, true, true];

    /** Cells from the arena's centre. */
    public static int[] SLOT_DX = [0, -4, 0, 4, 0, -8, -5, -8, -4, -3, 2, 4];

    public static int[] SLOT_DY = [0, 0, -4, 0, 4, -6, -6, 6, 3, 9, 0, 0];

    public static int[] SLOT_SETUP = [TARGET, NONE, NONE, NONE, NONE, TARGET, NONE, HOLD, NONE, DISARMED, TARGET, TARGET];

    /** The triggers bound to it, as bits of their indices. */
    public static int[] SLOT_BINDS = [(1 << TD_DECIDE) | (1 << TD_EVENT) | (1 << FATAL), 1 << FIRE, 0, 0, 1 << FIRE_ALLOWED, 1 << INCOMING, 0, 1 << RETALIATE, 0, 0, (1 << CRUSH) | (1 << CRUSHED), (1 << CRUSH) | (1 << CRUSHED)];

    /** Who attacks whom: (shooter, target). */
    public static int[] ATTACK_SHOOTER = [SF, SL, SP, SA, SDI, AR];

    public static int[] ATTACK_TARGET = [T1, T1, T1, T1, T2, VR];

    /** Most respawns of one slot. */
    public static long MAX_SPAWNS = 40;

    public static long[] UNIT = new long[UNITS];

    public static long[] SPAWNS = new long[UNITS];

    public static long Unit(int slot)
    {
        return UNIT[slot];
    }

    public static long Center()
    {
        return Arena(COMBAT);
    }

    /**
     * Where a slot's offset counts from: the GIs line up east of the crusher
     * where it stands, the others from the arena's centre.
     */
    public static long Anchor(int slot)
    {
        if (slot != I1 && slot != I2) {
            return Center();
        }
        var tank = Unit(CT);
        var cell = Sim.Get(tank, Prop.Cell);
        if (Sim.LastStatus == Vera20k.Status.Ok && Alive(tank)) {
            return cell;
        }
        return Offset(Center(), -3, 9);
    }

    /** The current frame. */
    public static long Clock()
    {
        return (long)Sim.Frame();
    }

    public static bool AllMarked()
    {
        for (var i = 0; i < MARKS.Length; i++) {
            if (!Marked(MARKS[i])) {
                return false;
            }
        }
        return true;
    }

    /** Respawns the dead, rebinds their triggers and keeps the attackers on their targets; runs on a schedule. */
    public static void Upkeep()
    {
        if (AllMarked()) {
            return;
        }
        for (var slot = 0; slot < UNITS; slot++) {
            if (Alive(Unit(slot)) || SPAWNS[slot] >= MAX_SPAWNS) {
                continue;
            }
            var house = SLOT_ENEMY[slot] ? Enemy() : Player();
            var made = Spawn(Offset(Anchor(slot), SLOT_DX[slot], SLOT_DY[slot]), SLOT_ID[slot], house);
            if (made == Refs.None) {
                continue;
            }
            SPAWNS[slot] = SPAWNS[slot] + 1;
            UNIT[slot] = made;
            if (slot == T2) {
                shield = SHIELD_POOL;
            }
            var binds = SLOT_BINDS[slot];
            for (var key = 0; key < TRIGGERS.Length; key++) {
                if ((binds & (1 << key)) == 0) {
                    continue;
                }
                var t = TRIGGERS[key];
                if (t != Refs.None) {
                    TriggerRef.Bind(t, made);
                }
            }
            var setup = SLOT_SETUP[slot];
            if (setup == DISARMED || setup == TARGET) {
                Modifier.OverrideWith(made, Prop.DisableWeapons, 1, -1);
            }
            if (setup == TARGET) {
                if (Actions.SetMission(made, Mission.Sleep, Refs.None) != Vera20k.Status.Ok) {
                    Actions.SetMission(made, Mission.Sticky, Refs.None);
                }
            }
            else {
                if (setup == HOLD) {
                    Actions.SetMission(made, Mission.Sticky, Refs.None);
                }
            }
        }
        for (var i = 0; i < ATTACK_SHOOTER.Length; i++) {
            var shooter = Unit(ATTACK_SHOOTER[i]);
            var target = Unit(ATTACK_TARGET[i]);
            if (Alive(shooter) && Alive(target)) {
                var current = Sim.Get(shooter, Prop.Target);
                if (Sim.LastStatus != Vera20k.Status.Ok || current != target) {
                    Actions.SetMissionOn(shooter, Mission.Attack, target);
                }
            }
        }
        DriveCrusher();
    }

    // ----------------------------------------------------------------- State
    /** `TakeDamage` decision: T1's expected health and the decision's frame. */
    public static long tdExpect = 0;

    public static long tdFrame = 0;

    /** `DamageIncoming`: the shield pool, T2's health at a fully absorbed hit and its frame. */
    public static long SHIELD_POOL = 5000;

    public static long shield = SHIELD_POOL;

    public static long diHealth = 0;

    public static long diFrame = 0;

    /** `FatalDamage`: the dead T1's cell, the ore and overlay count around it before, and the frame. */
    public static long fatalCell = 0;

    public static long fatalOre = 0;

    public static long fatalOverlays = 0;

    public static long fatalFrame = 0;

    /** `Fire`: the doubled shot's frame and the hits counted since. */
    public static long fireFrame = 0;

    public static long fireHits = 0;

    /** The shell's projectile type ID + 1 (0 unknown). */
    public static long shellType = 0;

    /** The shell type value `Launch` and `ProjectileFrame` are bound to. */
    public static long shellBound = 0;

    /** `FireAllowed`: refusals so far and the frame fire was allowed. */
    public static long faRefusals = 0;

    public static long faOpen = 0;

    public static long FA_REFUSE = 3;

    /** `Retaliate`: the frame of a refusal the engine would have retaliated for. */
    public static long retFrame = 0;

    /** `Launch`: the tracked bullet, its launch position and frame. */
    public static long launchBullet = 0;

    public static long launchX = 0;

    public static long launchY = 0;

    public static long launchZ = 0;

    public static long launchFrame = 0;

    /** Straight up first, this far, at this speed. */
    public static long RISE = 1024;

    public static long RISE_SPEED = 96;

    /** The path's two points, reused: a decision handler allocates nothing. */
    public static long[] PATH = new long[6];

    /** `ProjectileFrame`: the bullets answered and not yet checked (a ring). */
    public static int PF_RING = 4;

    public static long[] PF_BULLETS = new long[PF_RING];

    public static int pfNext = 0;

    public static long PF_MARKER = 0x5eedc0de;

    /** `CrushAllowed`: the spared victim and its frame, the allowed one, and what was seen (bit 0 spared alive, bit 1 allowed crushed). */
    public static long spared = 0;

    public static long sparedFrame = 0;

    public static long allowed = 0;

    public static long crushSeen = 0;

    /** The crusher's leg: even east, odd west. */
    public static long crushLeg = 0;

    /** The frame the current leg started. */
    public static long legSince = 0;

    // --------------------------------------------------------------- Exports
    /** The initialization. */
    public static void Init()
    {
    }

    /** At scenario start. */
    public static void Start()
    {
    }

    /** The frame the arena opens: the houses and the arena are known. */
    public static void Open()
    {
        Make(TD_DECIDE, Trigger.On(EventKind.TakeDamage).Decide(Dispatch.OnDecision(TakeDamage)).Create());
        Make(TD_EVENT, Trigger.On(EventKind.TakeDamage).Enqueue(Dispatch.OnEvent(OnTakeDamage)).Create());
        Make(INCOMING, Trigger.On(EventKind.DamageIncoming).Decide(Dispatch.OnDecision(Incoming)).Create());
        Make(FATAL, Trigger.On(EventKind.FatalDamage).Decide(Dispatch.OnDecision(Fatal)).Create());
        Make(FIRE, Trigger.On(EventKind.Fire).Decide(Dispatch.OnDecision(Fire)).Create());
        Make(FIRE_ALLOWED, Trigger.On(EventKind.FireAllowed).Decide(Dispatch.OnDecision(FireAllowed)).Create());
        Make(RETALIATE, Trigger.On(EventKind.Retaliate).Decide(Dispatch.OnDecision(Retaliate)).Create());
        Make(CRUSH, Trigger.On(EventKind.CrushAllowed).Decide(Dispatch.OnDecision(Crush)).Create());
        Make(CRUSHED, Trigger.On(EventKind.Crushed).Enqueue(Dispatch.OnEvent(OnCrushed)).Create());
        Upkeep();
    }

    /** Every later frame. */
    public static void Frame(int at)
    {
        var now = (long)at;
        if (now % 30 == 0) {
            Upkeep();
        }
        BindShellType();
        CheckTakeDamage(now);
        CheckIncoming(now);
        CheckFatal(now);
        CheckRetaliate(now);
        CheckLaunch(now);
        CheckProjectileFrame();
        CheckCrush(now);
    }

    // ----------------------------------------------------------- TakeDamage
    /** Halves T1's damage and notes the health it must have afterwards. */
    public static void TakeDamage(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        var victim = d.Event.Subject;
        var damage = d.Previous;
        if (victim != Unit(T1) || damage <= 0) {
            return;
        }
        var answer = damage / 2;
        Decision.Set(ref d, answer);
        var health = Sim.Get(victim, Prop.Health);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        tdExpect = health - Math.Min(answer, health);
        tdFrame = Clock();
    }

    public static void CheckTakeDamage(long now)
    {
        var at = tdFrame;
        if (at == 0 || now <= at || Marked("combat.take_damage")) {
            return;
        }
        tdFrame = 0;
        var expect = tdExpect;
        if (expect <= 0) {
            return;
        }
        var health = Sim.Get(Unit(T1), Prop.Health);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        if (health == expect) {
            Mark("combat.take_damage");
        }
        else {
            BenchFail("combat.take_damage", "health after the halved hit differs");
        }
    }

    /** The delivered `TakeDamage` on T1: the mark, and the hits by shooter for `Fire` and `FireAllowed`. */
    public static void OnTakeDamage(EventRecord e)
    {
        if (FinaleStarted()) {
            return;
        }
        if (e.Value > 0 && e.Subject != Refs.None) {
            Mark("combat.take_damage_event");
        }
        var attacker = e.Other;
        if (attacker == Refs.None) {
            return;
        }
        var now = Clock();
        if (attacker == Unit(SF)) {
            var shot = fireFrame;
            if (shot > 0 && now >= shot && now - shot < 50) {
                fireHits++;
                if (fireHits >= 2) {
                    Mark("combat.fire");
                }
            }
        }
        if (attacker == Unit(SA)) {
            if (faOpen == 0) {
                if (faRefusals > 0) {
                    BenchFail("combat.fire_allowed", "the shooter fired while refused");
                }
            }
            else {
                if (faRefusals >= FA_REFUSE) {
                    Mark("combat.fire_allowed");
                }
            }
        }
    }

    // ------------------------------------------------------- DamageIncoming
    /** A shield on T2: the pool absorbs incoming damage at the entry. */
    public static void Incoming(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        var victim = d.Event.Subject;
        var damage = d.Event.Value;
        if (victim != Unit(T2) || damage <= 0 || d.Event.Value2 < 0) {
            return;
        }
        var pool = shield;
        var absorbed = Math.Min(damage, pool);
        shield = pool - absorbed;
        Decision.Set(ref d, damage - absorbed);
        var health = Sim.Get(victim, Prop.Health);
        if (Sim.LastStatus == Vera20k.Status.Ok && absorbed == damage) {
            diHealth = health;
            diFrame = Clock();
        }
        else {
            diFrame = 0;
        }
    }

    public static void CheckIncoming(long now)
    {
        var at = diFrame;
        if (at == 0 || now <= at || Marked("combat.damage_incoming")) {
            return;
        }
        diFrame = 0;
        var health = Sim.Get(Unit(T2), Prop.Health);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        if (health == diHealth) {
            Mark("combat.damage_incoming");
        }
        else {
            BenchFail("combat.damage_incoming", "an absorbed hit still took health");
        }
    }

    // ---------------------------------------------------------- FatalDamage
    public static long aroundOre = 0;

    public static long aroundOverlays = 0;

    /** Ore and the number of overlaid cells on and around `cell`, into `aroundOre` and `aroundOverlays`. */
    public static void TiberiumAround(long cell)
    {
        long ore = 0;
        long overlays = 0;
        for (var dy = -1; dy <= 1; dy++) {
            for (var dx = -1; dx <= 1; dx++) {
                var c = Offset(cell, dx, dy);
                var amount = Cell.Ore(c);
                if (Sim.LastStatus == Vera20k.Status.Ok) {
                    ore += amount;
                }
                var overlay = Cell.Overlay(c);
                if (Sim.LastStatus == Vera20k.Status.Ok && overlay != Refs.None) {
                    overlays++;
                }
            }
        }
        aroundOre = ore;
        aroundOverlays = overlays;
    }

    /** T1's death plan with the Tiberium remains bit. */
    public static void Fatal(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        if (d.Event.Subject != Unit(T1)) {
            return;
        }
        var x = d.Event.X;
        var y = d.Event.Y;
        if (x < 0 || y < 0) {
            return;
        }
        var cell = Cell.At((x / Cell.LeptonsPerCell) & 0xffff, (y / Cell.LeptonsPerCell) & 0xffff);
        TiberiumAround(cell);
        Decision.Set(ref d, Decision.WithFlags(ref d, FatalDamageDecision.TIBERIUM_REMAINS, true));
        fatalCell = cell;
        fatalOre = aroundOre;
        fatalOverlays = aroundOverlays;
        fatalFrame = Clock();
    }

    public static void CheckFatal(long now)
    {
        var at = fatalFrame;
        if (at == 0 || now <= at || Marked("combat.fatal")) {
            return;
        }
        TiberiumAround(fatalCell);
        if (aroundOre > fatalOre || aroundOverlays > fatalOverlays) {
            fatalFrame = 0;
            Mark("combat.fatal");
        }
        else {
            if (now - at > 10) {
                // Nothing grew (land that takes no Tiberium, or three zero amounts):
                // the next T1 tries again.
                fatalFrame = 0;
            }
        }
    }

    // ----------------------------------------------------------------- Fire
    /** SF's shot plan: the native entry twice. Learns the shell's projectile type for `Launch` and `ProjectileFrame`. */
    public static void Fire(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        if (d.Event.Subject != Unit(SF)) {
            return;
        }
        var native = Decision.PreviousProjectile(ref d, 0);
        if (!native.IsValid) {
            return;
        }
        if (native.ProjectileType >= 0) {
            shellType = (long)native.ProjectileType + 1;
        }
        // The native entry is the area's entry 0: copy it into entry 1, answer 2.
        var second = Decision.Projectile(ref d, 1);
        if (!second.IsValid) {
            return;
        }
        second.CopyFrom(native);
        if (Decision.SetProjectileCount(ref d, 2)) {
            fireFrame = Clock();
            fireHits = 0;
        }
    }

    /** SA's first shots refused, then allowed. */
    public static void FireAllowed(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        if (d.Event.Subject != Unit(SA)) {
            return;
        }
        if (faOpen == 0 && faRefusals < FA_REFUSE) {
            Decision.Set(ref d, 0);
            faRefusals++;
        }
        else {
            Decision.Set(ref d, 1);
            if (faOpen == 0) {
                faOpen = Clock();
            }
        }
    }

    // ------------------------------------------------------------ Retaliate
    /** VR never retaliates; a refusal where the engine would have is checked. */
    public static void Retaliate(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        var victim = d.Event.Subject;
        if (victim != Unit(VR)) {
            return;
        }
        var source = d.Event.Other;
        var native = d.Native;
        Decision.Set(ref d, 0);
        if (native == 1 && source != Refs.None && source == Unit(AR) && !Targets(victim, source) && !Attacking(victim)) {
            retFrame = Clock();
        }
    }

    /** `victim.target() == Ok(target)`. */
    public static bool Targets(long victim, long target)
    {
        var t = Sim.Get(victim, Prop.Target);
        return Sim.LastStatus == Vera20k.Status.Ok && t == target;
    }

    /** `victim.mission() == Ok(Mission::Attack)`. */
    public static bool Attacking(long victim)
    {
        var m = Sim.Get(victim, Prop.Mission);
        return Sim.LastStatus == Vera20k.Status.Ok && m == (long)Mission.Attack;
    }

    public static void CheckRetaliate(long now)
    {
        var at = retFrame;
        if (at == 0 || now <= at || Marked("combat.retaliate")) {
            return;
        }
        retFrame = 0;
        var victim = Unit(VR);
        if (!Alive(victim)) {
            return;
        }
        // Its own scan may still pick the attacker; only a clean frame counts.
        if (!Targets(victim, Unit(AR)) && !Attacking(victim)) {
            Mark("combat.retaliate");
        }
    }

    // ------------------------------------------------------ Launch and frame
    /** Binds `Launch` and `ProjectileFrame` to the shell's projectile type once `SF`'s shot plan named it. */
    public static void BindShellType()
    {
        var shell = shellType;
        if (shell == 0) {
            return;
        }
        var was = shellBound;
        shellBound = shell;
        if (was == shell) {
            return;
        }
        if (TRIGGERS[LAUNCH] != Refs.None) {
            TriggerRef.Remove(TRIGGERS[LAUNCH]);
        }
        if (TRIGGERS[PFRAME] != Refs.None) {
            TriggerRef.Remove(TRIGGERS[PFRAME]);
        }
        var ty = Types.Make(NameKind.Projectile, (int)(shell - 1));
        Make(LAUNCH, Trigger.On(EventKind.Launch).Bind(ty).Decide(Dispatch.OnDecision(Launch)).Create());
        Make(PFRAME, Trigger.On(EventKind.ProjectileFrame).Bind(ty).Decide(Dispatch.OnDecision(ProjectileFrame)).Create());
    }

    /** SL's shells: straight up first, then down onto the target. */
    public static void Launch(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        var shooter = Unit(SL);
        if (shooter == Refs.None || d.Event.Subject != shooter) {
            return;
        }
        var bullet = d.Event.Projectile;
        var x = Sim.Get(bullet, Prop.X);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        var y = Sim.Get(bullet, Prop.Y);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        var z = Sim.Get(bullet, Prop.Z);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        var target = d.Event.Other;
        long endX = 0;
        long endY = 0;
        long endZ = 0;
        var onTarget = false;
        if (target != Refs.None) {
            endX = Sim.Get(target, Prop.X);
            var good = Sim.LastStatus == Vera20k.Status.Ok;
            endY = Sim.Get(target, Prop.Y);
            good = good && Sim.LastStatus == Vera20k.Status.Ok;
            endZ = Sim.Get(target, Prop.Z);
            onTarget = good && Sim.LastStatus == Vera20k.Status.Ok;
        }
        if (!onTarget) {
            var cell = d.Event.Cell;
            endX = (long)Cell.X(cell) * Cell.LeptonsPerCell + Cell.LeptonsPerCell / 2;
            endY = (long)Cell.Y(cell) * Cell.LeptonsPerCell + Cell.LeptonsPerCell / 2;
            endZ = z;
        }
        PATH[0] = x;
        PATH[1] = y;
        PATH[2] = z + RISE;
        PATH[3] = endX;
        PATH[4] = endY;
        PATH[5] = endZ;
        if (Decision.SetPath(ref d, PathKind.Waypoints, RISE_SPEED * Refs.FixedOne, 0, 0, PATH) && launchBullet == 0) {
            launchBullet = bullet;
            launchX = x;
            launchY = y;
            launchZ = z;
            launchFrame = Clock();
        }
    }

    public static void CheckLaunch(long now)
    {
        var bullet = launchBullet;
        if (bullet == Refs.None || Marked("combat.launch")) {
            return;
        }
        var x = Sim.Get(bullet, Prop.X);
        var good = Sim.LastStatus == Vera20k.Status.Ok;
        var y = Sim.Get(bullet, Prop.Y);
        good = good && Sim.LastStatus == Vera20k.Status.Ok;
        var z = Sim.Get(bullet, Prop.Z);
        good = good && Sim.LastStatus == Vera20k.Status.Ok;
        if (!good) {
            launchBullet = 0;
            return;
        }
        var dx = Math.Abs(x - launchX);
        var dy = Math.Abs(y - launchY);
        var rose = z > launchZ + 16;
        if (dx <= 32 && dy <= 32 && rose) {
            Mark("combat.launch");
        }
        else {
            if ((dx > 64 || dy > 64) && !rose) {
                launchBullet = 0;
                BenchFail("combat.launch", "the bullet left its path");
            }
            else {
                if (now - launchFrame > 40) {
                    launchBullet = 0;
                }
            }
        }
    }

    /** Shooters whose shells `ProjectileFrame` steps: every player tank on the range but SL. */
    public static int[] PF_SHOOTERS = [SP, SF, SA, AR];

    public static int Velocity(long bullet, Prop prop)
    {
        var v = Sim.Get(bullet, prop);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            v = 0;
        }
        if (v < (long)int.MinValue) {
            return int.MinValue;
        }
        if (v > (long)int.MaxValue) {
            return int.MaxValue;
        }
        return (int)v;
    }

    /** One step for each shell of the shooters above, once per shell: its own velocity, and module data to read back. */
    public static void ProjectileFrame(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        var bullet = d.Event.Projectile;
        var source = Sim.Get(bullet, Prop.Source);
        if (Sim.LastStatus != Vera20k.Status.Ok || source == Refs.None) {
            return;
        }
        var ours = false;
        for (var i = 0; i < PF_SHOOTERS.Length; i++) {
            if (Unit(PF_SHOOTERS[i]) == source) {
                ours = true;
            }
        }
        if (!ours || d.Event.Value < 0) {
            return;
        }
        for (var i = 0; i < PF_RING; i++) {
            if (PF_BULLETS[i] == bullet) {
                return;
            }
        }
        var vx = Velocity(bullet, Prop.VX);
        var vy = Velocity(bullet, Prop.VY);
        var vz = Velocity(bullet, Prop.VZ);
        var step = Decision.NewProjectileStep(ref d);
        if (!step.IsValid) {
            return;
        }
        step.Flags = ProjectileStep.SET_VELOCITY | ProjectileStep.SET_DATA;
        step.VelocityX = vx;
        step.VelocityY = vy;
        step.VelocityZ = vz;
        step.Data0 = PF_MARKER;
        PF_BULLETS[pfNext % PF_RING] = bullet;
        pfNext++;
    }

    public static void CheckProjectileFrame()
    {
        if (Marked("combat.projectile_frame")) {
            return;
        }
        for (var i = 0; i < PF_RING; i++) {
            var bullet = PF_BULLETS[i];
            if (bullet == Refs.None) {
                continue;
            }
            var data = Sim.Get(bullet, Prop.Data0);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                PF_BULLETS[i] = 0;
            }
            else {
                if (data == PF_MARKER) {
                    Mark("combat.projectile_frame");
                    return;
                }
                else {
                    PF_BULLETS[i] = 0;
                    BenchFail("combat.projectile_frame", "the step's module data was not kept");
                }
            }
        }
    }

    // ---------------------------------------------------------------- Crush
    /** The first GI the crusher meets is spared (each time), any other is crushed. */
    public static void Crush(ref DecideRecord d)
    {
        if (FinaleStarted()) {
            return;
        }
        var victim = d.Event.Subject;
        if (victim == Refs.None || (victim != Unit(I1) && victim != Unit(I2))) {
            return;
        }
        if (spared == Refs.None || spared == victim) {
            Decision.Set(ref d, 0);
            spared = victim;
            sparedFrame = Clock();
        }
        else {
            Decision.Set(ref d, 1);
            allowed = victim;
        }
    }

    public static void OnCrushed(EventRecord e)
    {
        if (FinaleStarted()) {
            return;
        }
        var victim = e.Subject;
        if (victim == Refs.None) {
            return;
        }
        if (victim == spared) {
            BenchFail("combat.crush", "a refused crush still crushed");
        }
        else {
            if (victim == allowed) {
                crushSeen |= 2;
            }
        }
    }

    public static void CheckCrush(long now)
    {
        if (Marked("combat.crush")) {
            return;
        }
        if ((crushSeen & 1) == 0 && !Alive(spared)) {
            spared = Refs.None;
        }
        var at = sparedFrame;
        if (at != 0 && now > at) {
            sparedFrame = 0;
            if (Alive(spared)) {
                crushSeen |= 1;
            }
        }
        if (crushSeen == 3) {
            Mark("combat.crush");
        }
    }

    /** The cell of the leg's GI (the other if that one is dead), `NO_HANDLE` for none. */
    public static long Goal(long leg)
    {
        var first = leg % 2 == 0 ? I1 : I2;
        var second = first ^ I1 ^ I2;
        long gi = Refs.None;
        if (Alive(Unit(first))) {
            gi = Unit(first);
        }
        else {
            if (Alive(Unit(second))) {
                gi = Unit(second);
            }
        }
        if (gi == Refs.None) {
            return Refs.None;
        }
        var cell = Sim.Get(gi, Prop.Cell);
        return Sim.LastStatus == Vera20k.Status.Ok ? cell : Refs.None;
    }

    /**
     * Drives the crusher onto the GIs' cells in turn, one leg each: the crush
     * is checked in the cell the crusher stands in, so its legs end on the GIs
     * themselves. A leg ends when the crusher reaches that cell or after 300
     * frames.
     */
    public static void DriveCrusher()
    {
        var tank = Unit(CT);
        if (Marked("combat.crush")) {
            return;
        }
        if (!Alive(tank)) {
            return;
        }
        var now = Clock();
        var leg = crushLeg;
        var here = Sim.Get(tank, Prop.Cell);
        var hereOk = Sim.LastStatus == Vera20k.Status.Ok;
        var target = Goal(leg);
        var reached = target != Refs.None && hereOk && here == target;
        if (reached || now - legSince > 300) {
            leg++;
            crushLeg = leg;
            legSince = now;
        }
        else {
            var moving = Sim.Get(tank, Prop.Moving);
            if (Sim.LastStatus == Vera20k.Status.Ok && moving != 0) {
                return;
            }
        }
        var cell = Goal(leg);
        if (cell != Refs.None) {
            Actions.SetMission(tank, Mission.Move, cell);
        }
    }

    public static void Initialize()
    {
    }
}
