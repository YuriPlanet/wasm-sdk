using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.ControlBench.Simulation.BenchModule;
using static Examples.ControlBench.Simulation.FinaleModule;
using static Examples.ControlBench.Simulation.VarsModule;

namespace Examples.ControlBench.Simulation;

internal static class BasicsModule
{
    /** Every mark this area reaches in the bench scene. */
    public static string[] MARKS = ["basics.frame", "basics.random", "basics.log", "basics.has-kind", "basics.name-techno", "basics.name-weapon", "basics.name-warhead", "basics.name-projectile", "basics.name-anim", "basics.name-voxelanim", "basics.name-particles", "basics.name-super", "basics.name-country", "basics.name-variable", "basics.name-property", "basics.name-action", "basics.name-string", "basics.name-event", "basics.object-props", "basics.object-more", "basics.get-many", "basics.house-props", "basics.type-props", "basics.weapon-props", "basics.warhead-props", "basics.cell-props", "basics.waypoint-cell", "basics.global-props", "basics.relation", "basics.visible", "basics.engage", "basics.revealed", "basics.placeable", "basics.factory", "basics.set-health", "basics.set-rank", "basics.set-owner", "basics.set-mission", "basics.set-ammo", "basics.set-online", "basics.mod-compose", "basics.mod-group", "basics.mod-unmodify", "basics.mod-props", "basics.mod-expire", "basics.find-modifiers", "basics.mod-firepower", "basics.mod-armor", "basics.mod-speed", "basics.mod-rof", "basics.mod-range", "basics.mod-range-extra", "basics.mod-crit", "basics.mod-unkillable", "basics.mod-cloakable", "basics.mod-decloak", "basics.mod-noweapons", "basics.mod-immunity", "basics.mod-rot", "basics.var-defaults", "basics.var-global", "basics.var-house", "basics.var-object", "basics.var-lookup", "basics.find-var", "basics.find-objects", "basics.find-objects-area", "basics.find-houses", "basics.find-cells-map", "basics.find-cells-circle", "basics.find-cells-rect", "basics.find-supers", "basics.ini-entry", "basics.ini-key", "basics.module-event", "basics.type-name", "basics.points", "basics.game-mode", "basics.buildable", "basics.find-types", "basics.animating", "basics.nearby-enemies", "basics.cloaked", "basics.target-in-range", "basics.can-fire", "basics.door-open"];

    public static string EVENT_NAME = "Bench.BasicsEvent";

    /** The TechnoType section that holds `Bench.Key=` in `rulesmd.ini`. */
    public static string KEY_SECTION = UnitNames.BattleFortress;

    public static string KEY_VALUE = "Bench,7";

    public static long ONE = Refs.FixedOne;

    public static long HALF = Refs.FixedOne / 2;

    public static long TWO = Refs.FixedOne * 2;

    public static long THREE = Refs.FixedOne * 3;

    public static long QUARTER = Refs.FixedOne / 4;

    // ----------------------------------------------------------------- State
    /** The module event `Bench.BasicsEvent`, `NO_ID` until registered. */
    public static int benchEvent = -1;

    /** The frame the arena opened. */
    public static long openAt = 0;

    /** Player MTNK for reads and modifiers. */
    public static long unitA = Refs.None;

    /** Player MTNK for writes. */
    public static long unitB = Refs.None;

    /** Enemy HTNK. */
    public static long unitE = Refs.None;

    /** The building for the `Online` write. */
    public static long building = Refs.None;

    /** The superweapon type granted to the player. */
    public static long superKind = Refs.None;

    /** The modifier left to expire. */
    public static long expiring = Refs.None;

    /** `IniEntry` records seen right: bit 0 the first entry, bit 1 the second. */
    public static int entries = 0;

    /** Player MTNK that cloaks and uncloaks, and whether it read cloaked (and `ForceDecloak` was added). */
    public static long cloaker = Refs.None;

    public static bool cloakSeen = false;

    /** Player MTNK for the target reads and its enemy target. */
    public static long shooter = Refs.None;

    public static long foe = Refs.None;

    /** The player's own war factory, and whether its door read shut. */
    public static long warFactory = Refs.None;

    public static bool doorShut = false;

    public static long[] OUT = new long[16];

    public static long[] OUT8 = new long[8];

    public static long[] OUT4 = new long[4];

    public static long[] OUT1 = new long[1];

    public static long[] OUT64 = new long[64];


    public static long TankType()
    {
        return Rules.TechnoType(UnitNames.GrizzlyTank);
    }

    /** `lookup(kind, name) == Ok(id)`. */
    public static bool LookupIs(NameKind kind, string name, int id)
    {
        var found = Sim.Lookup(kind, name);
        return Ok() && found == id;
    }

    /** `name_of(kind, id) == Ok(name)`: the name, `null` when it does not answer. */
    public static string? NameOrNull(NameKind kind, int id)
    {
        var name = Sim.NameOf(kind, id);
        return Ok() ? name : null;
    }

    /** Whether the latest call that wrote or created answered `status`. */
    public static bool Answered(Status status)
    {
        return Sim.LastStatus == status;
    }

    // --------------------------------------------------------------- Exports
    /** The initialization: the INI names (RFC 0001 section 6h). */
    public static void Init()
    {
        if (Ini.Registry("Bench.Registry", IniEntry) != Vera20k.Status.Ok) {
            BenchFail("basics.ini-entry", "ini::registry failed");
        }
        if (Ini.Key("Bench.Key", IniSection.TechnoType, IniKey) != Vera20k.Status.Ok) {
            BenchFail("basics.ini-key", "ini::key failed");
        }
        var @event = Ini.Event(EVENT_NAME, EventScope.Object);
        if ((int)@event != -1) {
            benchEvent = @event;
        }
        else {
            BenchFail("basics.module-event", "ini::event failed");
        }
    }

    public static void Start()
    {
    }

    /** The frame the arena opens: the houses and the arena are known. */
    public static void Open()
    {
        openAt = (long)Sim.Frame();
        var home = Arena(BASICS);
        unitA = Spawn(home, UnitNames.GrizzlyTank, Player());
        unitB = Spawn(Offset(home, 2, 0), UnitNames.GrizzlyTank, Player());
        // The enemy tank stands away from ours, its weapons off.
        int[] dxs = [-7, -7, 0, 4];
        int[] dys = [-7, 0, -7, -6];
        for (var i = 0; i < 4; i++) {
            var e = Spawn(Offset(home, dxs[i], dys[i]), UnitNames.RhinoTank, Enemy());
            if (e != Refs.None) {
                unitE = e;
                break;
            }
        }
        if (unitE != Refs.None) {
            Modifier.Create(unitE, Prop.DisableWeapons, ModifierOp.Override, 1, -1, 0, 99);
        }
        // The module event's listener, on A.
        if (benchEvent >= 0 && unitA != Refs.None) {
            var t = Trigger.OnModuleEvent(benchEvent).Bind(unitA).Enqueue(Dispatch.OnEvent(ModuleEvent)).Create();
            if (!Made(t)) {
                BenchFail("basics.module-event", "its trigger could not be made");
            }
        }
        // A one-time superweapon for the player, for the `SuperWeapons` scope.
        // Retain the alternate rules spelling as a fallback.
        string[] supers = [SuperWeaponNames.Paradrop, "AmerParaDropSpecial", SuperWeaponNames.NuclearMissile];
        for (var i = 0; i < supers.Length; i++) {
            var kind = Rules.SuperWeaponType(supers[i]);
            if (kind == Refs.None) {
                continue;
            }
            if (Sim.HasKind(1, 33) && Actions.OneTimeSuperWeapon(Player(), kind) == Vera20k.Status.Ok) {
                superKind = kind;
            }
            break;
        }
    }

    /** Every later frame: one check group per frame, then the polls. */
    public static void Frame(int now)
    {
        var step = (long)now - openAt;
        switch ((int)step)
        {
            case 1:
                HostCalls(now);
                break;
            case 2:
                NamesRules();
                break;
            case 3:
                NamesEngine();
                break;
            case 4:
                ObjectReads();
                break;
            case 5:
                HouseAndTypeReads();
                break;
            case 6:
                CellAndGlobalReads(now);
                break;
            case 7:
                ViewpointReads();
                break;
            case 8:
                Revealed();
                break;
            case 9:
                Variables();
                break;
            case 10:
                FindObjectsAndHouses();
                break;
            case 11:
                FindCellsAndSupers();
                break;
            case 12:
                WriteHealthAndRank();
                break;
            case 13:
                WriteOwnerAway();
                break;
            case 14:
                WriteOwnerBack();
                break;
            case 15:
                WriteMission();
                break;
            case 16:
                TypeNameAndPoints();
                break;
            case 17:
                WriteAmmo();
                break;
            case 18:
                SpawnBuilding();
                break;
            case 19:
                WriteOnline();
                break;
            case 20:
                ModifierCompose();
                break;
            case 21:
                ModifierGroup();
                break;
            case 22:
                ModifierProps();
                break;
            case 23:
                GameMode();
                break;
            case 24:
                Stat(Prop.ArmorMultiplier, "basics.mod-armor");
                break;
            case 25:
                Stat(Prop.SpeedMultiplier, "basics.mod-speed");
                break;
            case 26:
                Stat(Prop.ROFMultiplier, "basics.mod-rof");
                break;
            case 27:
                Stat(Prop.WeaponRangeMultiplier, "basics.mod-range");
                break;
            case 28:
                RangeExtra();
                break;
            case 29:
                PhobosStats();
                break;
            case 30:
                Flag(Prop.Cloakable, "basics.mod-cloakable");
                break;
            case 31:
                Flag(Prop.ForceDecloak, "basics.mod-decloak");
                break;
            case 32:
                Immunity();
                break;
            case 33:
                Stat(Prop.ROTMultiplier, "basics.mod-rot");
                break;
            case 34:
                ModifierExpireStart();
                break;
            case 35:
                FindTypes();
                break;
            case 40:
                RaiseEvent();
                break;
            case 42:
                ModifierExpireCheck();
                break;
            case 45:
                if (Alive(unitE)) {
                    Actions.Remove(unitE);
                }
                break;
            case 47:
                NearbyEnemies();
                break;
            case 50:
                CloakStart();
                break;
            case 60:
                TargetStart();
                break;
            default:
                break;
        }
        if (step >= 51 && step <= 900 && !Marked("basics.cloaked")) {
            CloakPoll(step == 900);
        }
        if (step >= 61 && step <= 900 && !Marked("basics.can-fire")) {
            TargetPoll(step, step == 900);
        }
        if (step >= 35 && step % 100 == 35 && !Marked("basics.buildable")) {
            BuildablePoll();
        }
        if (step >= 100 && !Marked("basics.door-open")) {
            DoorPoll(step);
        }
        if (step >= 15 && step <= 60 && !Marked("basics.set-mission")) {
            MissionPoll();
        }
        if (step > 45 && step % 200 == 0 && !Marked("basics.module-event") && step < 2000) {
            RaiseEvent();
        }
        if (step >= 60 && step % 30 == 0 && !Marked("basics.factory")) {
            FactoryPoll();
        }
        if (step >= 100 && step % 50 == 0 && !Marked("basics.placeable")) {
            PlaceablePoll();
        }
    }

    // ------------------------------------------------------------ Host calls
    public static void HostCalls(int now)
    {
        Check("basics.frame", Sim.Frame() == now && now > 0, "frame() differs");
        bool inRange = true;
        for (var i = 0; i < 8; i++) {
            var n = Sim.Random(3, 9);
            inRange = inRange && n >= 3 && n <= 9;
        }
        Check("basics.random", inRange, "random left its range");
        Sim.Log("Control Bench basics: log line");
        Mark("basics.log");
        var yes = Sim.HasKind(0, (int)EventKind.TakeDamage) && Sim.HasKind(1, (int)ActionKind.CreateObject) && Sim.HasKind(2, (int)Prop.Health) && Sim.HasKind(2, (int)Prop.FirepowerMultiplier) && Sim.HasKind(3, (int)NameKind.TechnoType) && Sim.HasKind(4, 3) && Sim.HasKind(4, 7) && Sim.HasKind(4, 8);
        var no = !Sim.HasKind(4, 4) && !Sim.HasKind(3, 22) && !Sim.HasKind(1, 1999);
        Check("basics.has-kind", yes && no, "has_kind answered a kind wrongly");
    }

    /** `lookup` then `nameOf` of the first of `names` that resolves. */
    public static void RoundTrip(NameKind kind, string[] names, string name)
    {
        for (var i = 0; i < names.Length; i++) {
            var candidate = names[i];
            var id = Sim.Lookup(kind, candidate);
            if (!Ok()) {
                continue;
            }
            var back = NameOrNull(kind, id);
            Check(name, back != null && back.ToLowerInvariant() == candidate.ToLowerInvariant(), "name_of does not give the looked-up name back");
            return;
        }
        BenchFail(name, "no candidate name resolves");
    }

    public static void NamesRules()
    {
        RoundTrip(NameKind.TechnoType, [UnitNames.GrizzlyTank, UnitNames.RhinoTank], "basics.name-techno");
        RoundTrip(NameKind.Weapon, [WeaponNames.Cannon105Mm, WeaponNames.Cannon120Mm, WeaponNames.M60], "basics.name-weapon");
        RoundTrip(NameKind.Warhead, [WarheadNames.ArmorPiercing, WarheadNames.HighExplosive, WarheadNames.SmallArms], "basics.name-warhead");
        RoundTrip(NameKind.Projectile, [ProjectileNames.Cannon, ProjectileNames.Invisible, ProjectileNames.InvisibleLow, ProjectileNames.InvisibleHigh], "basics.name-projectile");
        RoundTrip(NameKind.Anim, [AnimationNames.Twlt070, AnimationNames.SmallExplosion], "basics.name-anim");
    }

    public static void NamesEngine()
    {
        RoundTrip(NameKind.VoxelAnim, [VoxelAnimationNames.Tire, VoxelAnimationNames.Piece, VoxelAnimationNames.Pebble], "basics.name-voxelanim");
        RoundTrip(NameKind.ParticleSystem, [ParticleSystemNames.Sparks, ParticleSystemNames.FireStream, ParticleSystemNames.GasCloud], "basics.name-particles");
        RoundTrip(NameKind.SuperWeapon, [SuperWeaponNames.NuclearMissile, SuperWeaponNames.LightningStorm, SuperWeaponNames.Paradrop], "basics.name-super");
        // Properties and action kinds have fixed numbers.
        var health = LookupIs(NameKind.Property, "Health", (int)Prop.Health);
        var passable = LookupIs(NameKind.Property, "Passable.Foot", (int)Prop.Passable_Foot);
        var rot = NameOrNull(NameKind.Property, (int)Prop.ROTMultiplier);
        Check("basics.name-property", health && passable && rot != null && rot == "ROTMultiplier", "Property names and IDs differ");
        var create = LookupIs(NameKind.ActionKind, "CreateObject", (int)ActionKind.CreateObject);
        var logName = NameOrNull(NameKind.ActionKind, (int)ActionKind.Log);
        Check("basics.name-action", create && logName != null && logName == "Log", "ActionKind names and IDs differ");
        // The module event this area registered.
        var @event = benchEvent;
        var id = LookupIs(NameKind.ModuleEvent, EVENT_NAME, @event);
        var back = NameOrNull(NameKind.ModuleEvent, @event);
        Check("basics.name-event", @event >= 0 && id && back != null && back == EVENT_NAME, "ModuleEvent lookup and name_of disagree");
    }

    // ------------------------------------------------------------ Properties
    public static Prop[] OBJECT_PROPS = [Prop.Type, Prop.Owner, Prop.Category, Prop.Health, Prop.Strength, Prop.HealthPercent, Prop.X, Prop.Y, Prop.Z, Prop.Cell, Prop.Rank];

    public static Prop[] OBJECT_MORE = [Prop.Layer, Prop.Target, Prop.Experience, Prop.Storage, Prop.Transport, Prop.PassengerCount, Prop.TransportSpaceLeft, Prop.DisguiseType, Prop.DisguiseOwner, Prop.Moving, Prop.Facing, Prop.TurretFacing, Prop.Armor, Prop.Destination, Prop.WeaponReady, Prop.Deployed, Prop.UnderConstruction, Prop.Parasite];

    public static Prop[] OWNER_HEALTH = [Prop.Owner, Prop.Health];

    public static long[] V11 = new long[11];

    public static long[] V18 = new long[18];

    public static long[] V4 = new long[4];

    public static long[] ONE_REF = new long[1];

    public static long[] TWO_REFS = new long[2];

    /** `get_many(&[reference], props, out).is_ok()`. */
    public static bool ReadOne(long reference, Prop[] props, long[] @out)
    {
        ONE_REF[0] = reference;
        Sim.GetMany(ONE_REF, props, @out);
        return Ok();
    }

    public static void ObjectReads()
    {
        var a = unitA;
        var mtnk = TankType();
        if (mtnk == Refs.None || !Alive(a)) {
            BenchFail("basics.object-props", "unit A is missing");
            return;
        }
        var v = V11;
        var read = ReadOne(a, OBJECT_PROPS, v);
        var strength = GetOr(mtnk, Prop.Strength, -1);
        long cell = v[9];
        Check("basics.object-props", read && v[0] == mtnk && v[1] == Player() && v[2] == (long)Category.Vehicle && v[3] > 0 && v[4] == strength && v[5] >= 1 && v[5] <= 100 && v[6] / Cell.LeptonsPerCell == (long)Cell.X(cell) && v[7] / Cell.LeptonsPerCell == (long)Cell.Y(cell) && v[10] == 0, "unit A's basic properties read wrong");
        var m = V18;
        read = ReadOne(a, OBJECT_MORE, m);
        var armor = GetOr(mtnk, Prop.Armor, -1);
        Check("basics.object-more", read && m[4] == Refs.None && m[5] == 0 && m[7] == Refs.None && m[8] == Refs.None && m[10] >= 0 && m[10] <= 255 && m[11] >= 0 && m[11] <= 255 && m[12] == armor && m[16] == 0 && m[17] == Refs.None, "unit A's 7.1 properties read wrong");
        // Two objects, two properties, row-major.
        var b = unitB;
        TWO_REFS[0] = a;
        TWO_REFS[1] = b;
        Sim.GetMany(TWO_REFS, OWNER_HEALTH, V4);
        read = Ok();
        var two = V4;
        var healthA = Sim.Get(a, Prop.Health);
        var okA = Ok();
        var healthB = Sim.Get(b, Prop.Health);
        var okB = Ok();
        Check("basics.get-many", read && two[0] == Player() && two[2] == Player() && okA && two[1] == healthA && okB && two[3] == healthB, "get_many differs from get");
    }

    public static Prop[] HOUSE_PROPS = [Prop.Index, Prop.Money, Prop.PowerOutput, Prop.PowerDrain, Prop.LowPower, Prop.IsDefeated, Prop.IsHuman, Prop.TechLevel, Prop.Country, Prop.ControlDomains];

    public static Prop[] TYPE_KEYS = [Prop.Category, Prop.Strength, Prop.Cost, Prop.Soylent, Prop.Speed, Prop.ROT, Prop.Crushable, Prop.Selfhealing, Prop.Explodes, Prop.Power, Prop.Sight, Prop.Ammo, Prop.InitialAmmo, Prop.Storage, Prop.Passengers, Prop.SizeLimit, Prop.TechLevel, Prop.Armor];

    public static Prop[] WEAPON_KEYS = [Prop.Damage, Prop.ROF, Prop.Burst, Prop.MinimumRange, Prop.Range];

    public static Prop[] WARHEAD_KEYS = [Prop.CellSpread, Prop.PercentAtMax, Prop.Wall, Prop.Wood, Prop.Sparky, Prop.Fire, Prop.Conventional, Prop.Rocker, Prop.InfDeath];

    public static long[] V20 = new long[20];

    public static long[] V5 = new long[5];

    public static long[] V9 = new long[9];

    public static void HouseAndTypeReads()
    {
        var v = V20;
        TWO_REFS[0] = Player();
        TWO_REFS[1] = Enemy();
        Sim.GetMany(TWO_REFS, HOUSE_PROPS, v);
        var read = Ok();
        Check("basics.house-props", read && v[6] == 1 && v[16] == 0 && v[0] != v[10] && v[5] == 0 && v[15] == 0, "house properties read wrong");
        // The player's country: a Country type reference, named and looked up.
        var country = Types.Id(v[8]);
        var name = NameOrNull(NameKind.Country, country);
        if (name != null) {
            Check("basics.name-country", LookupIs(NameKind.Country, name, country), "Country lookup differs from name_of");
        }
        else {
            BenchFail("basics.name-country", "the house's country has no name");
        }
        // 7.7: TechnoType, Weapon and Warhead keys.
        var mtnk = TankType();
        if (mtnk != Refs.None) {
            var t = V18;
            var typeRead = ReadOne(mtnk, TYPE_KEYS, t);
            Check("basics.type-props", typeRead && t[0] == (long)Category.Vehicle && t[1] > 0 && t[2] > 0 && t[4] > 0, "MTNK's type keys read wrong");
        }
        string[] weapons = [WeaponNames.Cannon105Mm, WeaponNames.Cannon120Mm, WeaponNames.M60];
        for (var i = 0; i < weapons.Length; i++) {
            var weapon = Rules.Weapon(weapons[i]);
            if (weapon == Refs.None) {
                continue;
            }
            var w = V5;
            var weaponRead = ReadOne(weapon, WEAPON_KEYS, w);
            Check("basics.weapon-props", weaponRead && w[0] > 0 && w[4] > 0, "the weapon's keys read wrong");
            break;
        }
        string[] warheads = [WarheadNames.ArmorPiercing, WarheadNames.HighExplosive, WarheadNames.SmallArms];
        for (var i = 0; i < warheads.Length; i++) {
            var warhead = Rules.Warhead(warheads[i]);
            if (warhead == Refs.None) {
                continue;
            }
            var w = V9;
            var warheadRead = ReadOne(warhead, WARHEAD_KEYS, w);
            Check("basics.warhead-props", warheadRead && w[0] >= 0, "the warhead's keys read wrong");
            break;
        }
    }

    public static Prop[] CELL_PROPS = [Prop.LandType, Prop.Height, Prop.Overlay, Prop.Ore, Prop.Waypoint, Prop.CellTag, Prop.Passable_Foot, Prop.Passable_Track, Prop.Passable_Wheel, Prop.Passable_Hover, Prop.Passable_Winged, Prop.Passable_Float, Prop.Passable_Amphibious, Prop.Passable_FloatBeach, Prop.Obstructed];

    public static Prop[] GLOBAL_PROPS = [Prop.Frame, Prop.PlayerCount, Prop.GameSpeed, Prop.Difficulty, Prop.MissionTimer, Prop.MissionTimerRunning, Prop.AmbientLight, Prop.IonStormActive];

    public static long[] V15 = new long[15];

    public static long[] V8 = new long[8];

    /** Unit A's cell, the arena's corner when it does not read. */
    public static long HomeOfA()
    {
        var cell = Sim.Get(unitA, Prop.Cell);
        return Ok() ? cell : Arena(BASICS);
    }

    public static void CellAndGlobalReads(int now)
    {
        var cell = HomeOfA();
        var v = V15;
        var read = ReadOne(cell, CELL_PROPS, v);
        // A tank stands there: tracks pass.
        Check("basics.cell-props", read && v[7] == 1 && v[3] >= 0, "the tank's cell reads wrong");
        var start = Waypoint.Number(0);
        Sim.Get(start, Prop.LandType);
        var land = Ok();
        Check("basics.waypoint-cell", land && Is(start, Prop.Waypoint, 0), "waypoint 0 does not read as its cell");
        var g = V8;
        var globalRead = ReadOne(Refs.Global, GLOBAL_PROPS, g);
        var globalFrame = Globals.Frame();
        var frameOk = Ok();
        Check("basics.global-props", globalRead && g[0] == (long)now && g[1] >= 1 && g[3] >= 0 && g[3] <= 2 && frameOk && globalFrame == (long)now, "global properties read wrong");
    }

    public static void ViewpointReads()
    {
        var a = unitA;
        var e = unitE;
        var mtnk = TankType();
        if (mtnk == Refs.None) {
            return;
        }
        var home = Arena(BASICS);
        var @out = OUT8;
        // The player sees its own house as itself and the enemy's tank as an enemy.
        var me = Query.Houses().SeenBy(Player()).Where(Prop.Relation, Op.Eq, (long)Relation.SameHouse).Page(@out, 0);
        var own = Ok() && me.Count == 1 && @out[0] == Player();
        bool hostile = false;
        var htnk = Rules.TechnoType(UnitNames.RhinoTank);
        if (htnk != Refs.None) {
            var found = Query.Objects().OwnedBy(Enemy()).OfType(htnk).SeenBy(Player()).Where(Prop.Relation, Op.Eq, (long)Relation.Enemy).Page(@out, 0);
            hostile = Ok() && Holds(@out, found.Count, e);
        }
        if (Alive(e)) {
            Check("basics.relation", own && hostile, "Relation read wrong");
        }
        // The player sees its own tank.
        var seen = Query.Objects().OwnedBy(Player()).OfType(mtnk).Near(home, 8 * Cell.LeptonsPerCell).SeenBy(Player()).Where(Prop.Visible, Op.Eq, 1).Page(@out, 0);
        Check("basics.visible", Ok() && Holds(@out, seen.Count, a), "the player does not see its own tank");
        // Engage with A as the shooter: any EngageResult reads.
        if (Alive(a) && Alive(e)) {
            var engaged = Query.Objects().OwnedBy(Enemy()).Near(home, 20 * Cell.LeptonsPerCell).SeenBy(a).Where(Prop.Engage, Op.Ge, 0).Page(@out, 0);
            Check("basics.engage", Ok() && Holds(@out, engaged.Count, e), "Engage did not read for the enemy tank");
            Check("basics.mod-noweapons", Is(e, Prop.DisableWeapons, 1), "DisableWeapons does not read back");
        }
    }

    public static void Revealed()
    {
        var cell = Sim.Get(unitA, Prop.Cell);
        if (!Ok()) {
            return;
        }
        var @out = OUT;
        var found = Query.Cells().Near(cell, 2 * Cell.LeptonsPerCell).SeenBy(Player()).Where(Prop.Revealed, Op.Eq, 1).Page(@out, 0);
        Check("basics.revealed", Ok() && Holds(@out, found.Count, cell), "the tank's own cell is not revealed");
    }

    public static Prop[] FACTORY_PROPS = [Prop.Factory_Building_Type, Prop.Factory_Building_Progress, Prop.Factory_Building_Ready, Prop.Factory_Building_Queued, Prop.Factory_Infantry_Type, Prop.Factory_Vehicle_Type];

    public static long[] V6 = new long[6];

    /** The enemy's factories, once it builds something. */
    public static void FactoryPoll()
    {
        var v = V6;
        if (!ReadOne(Enemy(), FACTORY_PROPS, v)) {
            BenchFail("basics.factory", "Factory properties do not read");
            return;
        }
        if (v[0] != Refs.None) {
            Check("basics.factory", v[1] >= 0 && v[1] <= 100 && v[3] >= 1, "the enemy's building factory reads wrong");
        }
    }

    /** `Placeable` for the enemy around its first building, with a power plant's footprint. */
    public static void PlaceablePoll()
    {
        var first = Query.Objects().OwnedBy(Enemy()).Where(Prop.Category, Op.Eq, (long)Category.Building).First();
        var cell = Sim.Get(first, Prop.Cell);
        if (!Ok()) {
            return;
        }
        var plant = Rules.TechnoType(BuildingNames.AlliedPowerPlant);
        if (plant == Refs.None) {
            plant = Rules.TechnoType(BuildingNames.TeslaReactor);
        }
        if (plant == Refs.None) {
            return;
        }
        var found = Query.Cells().Within(Offset(cell, -8, -8), 17, 17).OfType(plant).SeenBy(Enemy()).Where(Prop.Placeable, Op.Eq, 1).Page(OUT4, 0);
        if (Ok() && found.Count > 0) {
            Mark("basics.placeable");
        }
    }

    // ------------------------------------------------------------- Variables
    public static void Variables()
    {
        var a = unitA;
        var wave = BenchWave.Get();
        var waveOk = Ok();
        var score = BenchScore.Get(Player());
        var scoreOk = Ok();
        var tag = BenchTag.Get(a);
        var tagOk = Ok();
        Check("basics.var-defaults", waveOk && wave == 7 && scoreOk && score == 3 && tagOk && tag == 5, "declared defaults read wrong");
        bool global = BenchWave.Set(11) == Vera20k.Status.Ok;
        if (global) {
            var back = BenchWave.Get();
            global = Ok() && back == 11;
        }
        Check("basics.var-global", global, "the global variable does not read back");
        bool house = BenchScore.Set(Enemy(), 9) == Vera20k.Status.Ok;
        if (house) {
            var theirs = BenchScore.Get(Enemy());
            var theirsOk = Ok();
            var ours = BenchScore.Get(Player());
            house = theirsOk && theirs == 9 && Ok() && ours == 3;
        }
        Check("basics.var-house", house, "the house variable does not read back");
        bool @object = BenchTag.Set(a, 42) == Vera20k.Status.Ok;
        if (@object) {
            var onA = BenchTag.Get(a);
            var onAOk = Ok();
            var onB = BenchTag.Get(unitB);
            @object = onAOk && onA == 42 && Ok() && onB == 5;
        }
        Check("basics.var-object", @object, "the object variable does not read back");
        // `mod.` names this module's own declarations; raw `var_get` agrees.
        var plain = Sim.Lookup(NameKind.Variable, "BenchWave");
        var plainOk = Ok();
        var prefixed = Sim.Lookup(NameKind.Variable, "mod.BenchWave");
        var prefixedOk = Ok();
        bool rawOk = false;
        if (plainOk) {
            rawOk = Sim.VarGet(0, plain) == 11 && Sim.LastStatus == Vera20k.Status.Ok;
        }
        Check("basics.var-lookup", plainOk && plain >= 1000 && prefixedOk && plain == prefixed && rawOk, "lookup(Variable) with mod. differs");
        if (plainOk) {
            var name = NameOrNull(NameKind.Variable, plain);
            Check("basics.name-variable", name != null && name == "BenchWave", "name_of(Variable) differs");
        }
    }

    // ---------------------------------------------------------------- Search
    public static void FindObjectsAndHouses()
    {
        var a = unitA;
        var b = unitB;
        var @out = OUT;
        // A variable clause on the candidate: only A holds 42.
        var tag = Sim.Lookup(NameKind.Variable, "BenchTag");
        if (Ok()) {
            var found = Query.Objects().OwnedBy(Player()).WhereVariable(tag, Op.Eq, 42).Page(@out);
            Check("basics.find-var", Ok() && found.Count == 1 && @out[0] == a, "a variable clause found the wrong objects");
        }
        var mtnk = TankType();
        if (mtnk != Refs.None) {
            var found = Query.Objects().OwnedBy(Player()).OfType(mtnk).Where(Prop.Health, Op.Gt, 0).Page(@out, 0);
            Check("basics.find-objects", Ok() && Holds(@out, found.Count, a) && Holds(@out, found.Count, b), "owned_by/of_type/where_prop missed our tanks");
        }
        var home = HomeOfA();
        var inCircle = Query.Objects().OwnedBy(Player()).Near(home, 4 * Cell.LeptonsPerCell).Page(@out, 0);
        var circle = Ok() && Holds(@out, inCircle.Count, a);
        var inRect = Query.Objects().OwnedBy(Player()).Within(Offset(home, -3, -3), 7, 7).Page(@out, 0);
        var rect = Ok() && Holds(@out, inRect.Count, a);
        Check("basics.find-objects-area", circle && rect, "a circle or rectangle missed tank A");
        var humans = Query.Houses().Where(Prop.IsHuman, Op.Eq, 1).Page(@out, 0);
        var human = Ok() && humans.Count == 1 && @out[0] == Player();
        var houses = Query.Houses().Page(@out, 0);
        var all = Ok() && Holds(@out, houses.Count, Player()) && Holds(@out, houses.Count, Enemy());
        Check("basics.find-houses", human && all, "the house search is wrong");
    }

    public static Prop[] SUPER_PROPS = [Prop.Type, Prop.Ready, Prop.ChargePercent];

    public static long[] V3 = new long[3];

    public static void FindCellsAndSupers()
    {
        var home = HomeOfA();
        var one = OUT1;
        var first = Query.Cells().Page(one, 0);
        Check("basics.find-cells-map", Ok() && first.Count == 1 && one[0] != Refs.None, "the map has no first cell");
        // Within one cell of the centre: the cell and its four neighbours.
        var @out = OUT;
        var circle = Query.Cells().Near(home, Cell.LeptonsPerCell).Page(@out, 0);
        var circleOk = Ok() && circle.Count >= 1 && circle.Count <= 5 && Holds(@out, circle.Count, home);
        for (var i = 0; circleOk && i < circle.Count; i++) {
            var dx = Cell.X(@out[i]) - Cell.X(home);
            var dy = Cell.Y(@out[i]) - Cell.Y(home);
            if (dx * dx + dy * dy > 1) {
                circleOk = false;
            }
        }
        Check("basics.find-cells-circle", circleOk, "the circle of cells is wrong");
        var rect = Query.Cells().Within(home, 3, 3).Page(@out, 0);
        var rectOk = Ok() && rect.Count >= 1 && rect.Count <= 9;
        for (var i = 0; rectOk && i < rect.Count; i++) {
            var x = Cell.X(@out[i]);
            var y = Cell.Y(@out[i]);
            if (x < Cell.X(home) || x >= Cell.X(home) + 3 || y < Cell.Y(home) || y >= Cell.Y(home) + 3) {
                rectOk = false;
            }
        }
        Check("basics.find-cells-rect", rectOk, "the rectangle of cells is wrong");
        var kind = superKind;
        if (kind == Refs.None) {
            BenchFail("basics.find-supers", "no superweapon could be granted");
            return;
        }
        var found = Query.SuperWeapons().OwnedBy(Player()).OfType(kind).Page(@out);
        bool ownerOk = false;
        bool read = false;
        var v = V3;
        if (Ok() && found.Count == 1) {
            ownerOk = Is(@out[0], Prop.Owner, Player());
            read = ReadOne(@out[0], SUPER_PROPS, v);
        }
        Check("basics.find-supers", read && ownerOk && v[2] >= 0 && v[2] <= 100, "the granted superweapon was not found");
    }

    // ---------------------------------------------------------------- Writes
    public static void WriteHealthAndRank()
    {
        var b = unitB;
        var strength = Sim.Get(b, Prop.Strength);
        if (!Ok()) {
            BenchFail("basics.set-health", "unit B is missing");
            return;
        }
        var half = Math.Max(strength / 2, 1);
        var wrote = Techno.SetHealth(b, half) == Vera20k.Status.Ok && Is(b, Prop.Health, half);
        var zero = Techno.SetHealth(b, 0) == Vera20k.Status.Refused;
        Techno.SetHealth(b, strength);
        Check("basics.set-health", wrote && zero, "Health does not read back");
        var elite = Sim.Set(b, Prop.Rank, 2) == Vera20k.Status.Ok && Is(b, Prop.Rank, 2);
        var rookie = Sim.Set(b, Prop.Rank, 0) == Vera20k.Status.Ok && Is(b, Prop.Rank, 0);
        Check("basics.set-rank", elite && rookie, "Rank does not read back");
    }

    public static void WriteOwnerAway()
    {
        var b = unitB;
        if (Techno.SetOwner(b, Enemy()) != Vera20k.Status.Ok || !Is(b, Prop.Owner, Enemy())) {
            BenchFail("basics.set-owner", "Owner does not read back");
        }
    }

    public static void WriteOwnerBack()
    {
        var b = unitB;
        var wasEnemy = Is(b, Prop.Owner, Enemy());
        var back = Techno.SetOwner(b, Player()) == Vera20k.Status.Ok && Is(b, Prop.Owner, Player());
        Check("basics.set-owner", wasEnemy && back, "Owner does not read back");
    }

    public static void WriteMission()
    {
        var b = unitB;
        if (Alive(b) && Techno.SetMission(b, Mission.AreaGuard) != Vera20k.Status.Ok) {
            BenchFail("basics.set-mission", "the Mission write failed");
        }
    }

    public static void MissionPoll()
    {
        if (Is(unitB, Prop.Mission, (long)Mission.AreaGuard)) {
            Mark("basics.set-mission");
        }
    }

    /** A unit with ammo (whichever candidate type has `Ammo=`), emptied and refilled, then removed. */
    public static void WriteAmmo()
    {
        var spot = Offset(Arena(BASICS), 0, 4);
        string[] names = [UnitNames.V3Launcher, UnitNames.Harrier, UnitNames.BlackEagle];
        for (var i = 0; i < names.Length; i++) {
            var kind = Rules.TechnoType(names[i]);
            if (kind == Refs.None) {
                continue;
            }
            if (GetOr(kind, Prop.Ammo, 0) <= 0) {
                continue;
            }
            var armed = Spawn(spot, names[i], Player());
            if (armed == Refs.None) {
                continue;
            }
            var empty = Techno.SetAmmo(armed, 0) == Vera20k.Status.Ok && Is(armed, Prop.Ammo, 0);
            var one = Techno.SetAmmo(armed, 1) == Vera20k.Status.Ok && Is(armed, Prop.Ammo, 1);
            Actions.Remove(armed);
            Check("basics.set-ammo", empty && one, "Ammo does not read back");
            return;
        }
        BenchFail("basics.set-ammo", "no unit with ammo could be made");
    }

    /** A powered building of the player's (a type that drains power), for the `Online` write next frame. */
    public static void SpawnBuilding()
    {
        var spot = Offset(Arena(BASICS), 4, 4);
        string[] names = [BuildingNames.TeslaCoil, BuildingNames.PrismTower, BuildingNames.PatriotMissile, BuildingNames.AlliedBarracks, BuildingNames.SovietBarracks];
        for (var i = 0; i < names.Length; i++) {
            var kind = Rules.TechnoType(names[i]);
            if (kind == Refs.None) {
                continue;
            }
            if (GetOr(kind, Prop.Power, 0) >= 0) {
                continue;
            }
            var made = Spawn(spot, names[i], Player());
            if (made != Refs.None) {
                building = made;
                return;
            }
        }
        BenchFail("basics.set-online", "no powered building could be made");
    }

    public static void WriteOnline()
    {
        var b = building;
        if (b == Refs.None) {
            return;
        }
        var off = Techno.SetOnline(b, false) == Vera20k.Status.Ok && Is(b, Prop.Online, 0);
        var on = Techno.SetOnline(b, true) == Vera20k.Status.Ok && Is(b, Prop.Online, 1);
        // A tank has no Online.
        var tank = Fails(unitA, Prop.Online, Vera20k.Status.Unsupported);
        // Not in the working body mode, not a factory; a tank has neither.
        Check("basics.animating", Is(b, Prop.Animating, 0) && Fails(b, Prop.DoorOpen, Vera20k.Status.Unsupported) && Fails(unitA, Prop.Animating, Vera20k.Status.Unsupported), "Animating reads wrong");
        Actions.Remove(b);
        Check("basics.set-online", off && on && tank, "Online does not read back");
    }

    // ------------------------------------------------------------- Modifiers
    /** `modifier.remove().is_ok()` for a modifier whose creation answered `created`. */
    public static bool Removed(bool created, long m)
    {
        return created && Modifier.Remove(m) == Vera20k.Status.Ok;
    }

    /**
     * Add, Multiply and Override on `FirepowerMultiplier` of A: (1 + 0.5) * 2
     * = 3, the override 0.25 replaces it, and removing each restores.
     */
    public static void ModifierCompose()
    {
        var a = unitA;
        var fp = Prop.FirepowerMultiplier;
        var @base = Sim.Get(a, fp);
        var baseOk = Ok();
        var add = Modifier.Add(a, fp, HALF, 300);
        var addOk = Ok();
        var afterAdd = Is(a, fp, ONE + HALF);
        var mul = Modifier.Multiply(a, fp, TWO, 300);
        var mulOk = Ok();
        var afterMul = Is(a, fp, THREE);
        var over = Modifier.OverrideWith(a, fp, QUARTER, 300);
        var overOk = Ok();
        var afterOver = Is(a, fp, QUARTER);
        var overGone = Removed(overOk, over) && Is(a, fp, THREE);
        var addGone = Removed(addOk, add);
        var restGone = addGone && Removed(mulOk, mul);
        var restored = baseOk && Is(a, fp, @base);
        var composed = baseOk && @base == ONE && afterAdd && afterMul && afterOver;
        Check("basics.mod-compose", composed && overGone && restGone && restored, "Add/Multiply/Override compose wrong");
        Check("basics.mod-firepower", afterMul && restored, "FirepowerMultiplier does not read back");
    }

    /**
     * Two modifiers of one group on A: the second replaces the first; then
     * `unmodify` removes it, and a second `unmodify` answers `Gone`.
     */
    public static void ModifierGroup()
    {
        var a = unitA;
        var fp = Prop.FirepowerMultiplier;
        var first = Modifier.Create(a, fp, ModifierOp.Multiply, TWO, -1, 0, 9);
        var firstOk = Ok();
        var second = Modifier.Create(a, fp, ModifierOp.Multiply, THREE, -1, 0, 9);
        if (!firstOk || !Ok()) {
            BenchFail("basics.mod-group", "modify failed");
            return;
        }
        var replaced = Fails(first, Prop.Value, Vera20k.Status.Gone) && Is(second, Prop.Value, THREE) && Is(a, fp, THREE);
        Check("basics.mod-group", replaced, "the group did not replace");
        var gone = Modifier.Remove(second) == Vera20k.Status.Ok && Modifier.Remove(second) == Vera20k.Status.Gone && Fails(second, Prop.Value, Vera20k.Status.Gone) && Is(a, fp, ONE);
        Check("basics.mod-unmodify", gone, "unmodify did not remove");
    }

    public static Prop[] MODIFIER_PROPS = [Prop.Target, Prop.Property, Prop.Op, Prop.Value, Prop.Remaining, Prop.Source, Prop.Group, Prop.Origin];

    /** The 7.3 properties of a modifier with a source and a group, and the `Modifiers` scope. */
    public static void ModifierProps()
    {
        var a = unitA;
        var b = unitB;
        var m = Modifier.Create(a, Prop.ArmorMultiplier, ModifierOp.Multiply, ONE + HALF, 100, b, 5);
        if (!Ok()) {
            BenchFail("basics.mod-props", "modify failed");
            return;
        }
        var v = V8;
        var read = ReadOne(m, MODIFIER_PROPS, v);
        Check("basics.mod-props", read && v[0] == a && v[1] == (long)Prop.ArmorMultiplier && v[2] == (long)ModifierOp.Multiply && v[3] == ONE + HALF && v[4] >= 99 && v[4] <= 100 && v[5] == b && v[6] == 5, "the modifier's properties read wrong");
        var @out = OUT;
        var found = Query.Modifiers().Where(Prop.Target, Op.Eq, a).Page(@out);
        Check("basics.find-modifiers", Ok() && Holds(@out, found.Count, m), "the Modifiers scope missed the modifier");
        Modifier.Remove(m);
    }

    /** A 5-frame `SpeedMultiplier` on A, checked after it ran out. */
    public static void ModifierExpireStart()
    {
        var a = unitA;
        var m = Modifier.Multiply(a, Prop.SpeedMultiplier, HALF, 5);
        if (Ok() && Is(a, Prop.SpeedMultiplier, HALF)) {
            expiring = m;
        }
        else {
            BenchFail("basics.mod-expire", "the timed modifier did not apply");
        }
    }

    public static void ModifierExpireCheck()
    {
        var m = expiring;
        if (m == Refs.None) {
            return;
        }
        Check("basics.mod-expire", Fails(m, Prop.Remaining, Vera20k.Status.Gone) && Is(unitA, Prop.SpeedMultiplier, ONE), "the timed modifier did not expire");
    }

    /** A factor stat: doubled while the modifier lasts, back after `unmodify`. */
    public static void Stat(Prop prop, string name)
    {
        var a = unitA;
        var @base = Sim.Get(a, prop);
        if (!Ok()) {
            BenchFail(name, "the stat does not read");
            return;
        }
        var m = Modifier.Multiply(a, prop, TWO, 60);
        if (!Ok()) {
            BenchFail(name, "modify failed");
            return;
        }
        var doubled = Sim.Get(a, prop);
        var doubledOk = Ok();
        if (!doubledOk) {
            doubled = -1;
        }
        var gone = Modifier.Remove(m) == Vera20k.Status.Ok;
        var good = doubledOk && doubled == @base * 2 && gone && Is(a, prop, @base);
        if (!good) {
            Sim.Log("basics: " + name + " base " + @base.ToString() + " doubled " + doubled.ToString());
        }
        Check(name, good, "the stat does not read back");
    }

    /** A flag stat: an override of 1 reads 1. */
    public static void Flag(Prop prop, string name)
    {
        var a = unitA;
        var m = Modifier.OverrideWith(a, prop, 1, 60);
        if (!Ok()) {
            BenchFail(name, "modify failed");
            return;
        }
        var on = Is(a, prop, 1);
        var gone = Modifier.Remove(m) == Vera20k.Status.Ok;
        Check(name, on && gone, "the flag does not read back");
    }

    public static void RangeExtra()
    {
        var a = unitA;
        var extra = Prop.WeaponRangeExtra;
        var @base = Sim.Get(a, extra);
        if (!Ok()) {
            BenchFail("basics.mod-range-extra", "the stat does not read");
            return;
        }
        var m = Modifier.Add(a, extra, 256, 60);
        if (!Ok()) {
            BenchFail("basics.mod-range-extra", "modify failed");
            return;
        }
        var added = Is(a, extra, @base + 256);
        var gone = Modifier.Remove(m) == Vera20k.Status.Ok && Is(a, extra, @base);
        Check("basics.mod-range-extra", added && gone, "the extra range does not read back");
    }

    /** `CritMultiplier`, `CritExtraChance` and `Unkillable`: modifiers in a Phobos build, `Unsupported` (and `hasKind` 0) without one. */
    public static void PhobosStats()
    {
        var a = unitA;
        var crit = Prop.CritMultiplier;
        if (Sim.HasKind(2, (int)crit)) {
            Stat(crit, "basics.mod-crit");
            var extra = Prop.CritExtraChance;
            var m = Modifier.Add(a, extra, QUARTER, 60);
            if (Ok()) {
                if (!Is(a, extra, QUARTER)) {
                    BenchFail("basics.mod-crit", "CritExtraChance does not read back");
                }
                Modifier.Remove(m);
            }
        }
        else {
            Modifier.Multiply(a, crit, TWO, 60);
            var multiplyRefused = Answered(Vera20k.Status.Unsupported);
            Modifier.Add(a, Prop.CritExtraChance, QUARTER, 60);
            var refused = multiplyRefused && Answered(Vera20k.Status.Unsupported);
            Check("basics.mod-crit", refused, "crit without Phobos answered wrongly");
        }
        if (Sim.HasKind(2, (int)Prop.Unkillable)) {
            Flag(Prop.Unkillable, "basics.mod-unkillable");
        }
        else {
            Modifier.OverrideWith(a, Prop.Unkillable, 1, 60);
            Check("basics.mod-unkillable", Answered(Vera20k.Status.Unsupported), "Unkillable without Phobos answered wrongly");
        }
    }

    /** `ImmunityFlags`: an override mask reads back as itself; `Add` is not taken. */
    public static void Immunity()
    {
        var a = unitA;
        var prop = Prop.ImmunityFlags;
        var @base = Sim.Get(a, prop);
        if (!Ok()) {
            BenchFail("basics.mod-immunity", "ImmunityFlags does not read");
            return;
        }
        var m = Modifier.OverrideWith(a, prop, 0x55, 60);
        if (!Ok()) {
            BenchFail("basics.mod-immunity", "modify failed");
            return;
        }
        var on = Is(a, prop, 0x55);
        Modifier.Add(a, prop, 1, 60);
        var add = Answered(Vera20k.Status.Refused);
        var gone = Modifier.Remove(m) == Vera20k.Status.Ok && Is(a, prop, @base);
        Check("basics.mod-immunity", on && add && gone, "ImmunityFlags does not read back");
    }

    // ---------------------------------------------------------------- INI
    /** `[Bench.Registry]`: `BenchAlpha` (Value=11) then `BenchBeta` (22). */
    public static void IniEntry(EventRecord record)
    {
        if (FinaleStarted()) {
            return;
        }
        var section = record.EntryName;
        if (!Ok()) {
            BenchFail("basics.ini-entry", "the entry has no name");
            return;
        }
        var position = record.Value;
        string expectedName;
        long expectedValue;
        int bit;
        if (position == 0) {
            expectedName = "BenchAlpha";
            expectedValue = 11;
            bit = 1;
        }
        else {
            if (position == 1) {
                expectedName = "BenchBeta";
                expectedValue = 22;
                bit = 2;
            }
            else {
                BenchFail("basics.ini-entry", "an unexpected entry");
                return;
            }
        }
        var valueText = Rules.Get(section, "Value");
        var read = Ok();
        var value = Ini.Int(valueText, -1);
        read = read && Ok();
        if (section != expectedName || !read || value != expectedValue) {
            BenchFail("basics.ini-entry", "the entry or its Value reads wrong");
            return;
        }
        // The entry name is an engine string: name_of and lookup agree.
        var id = record.Args;
        var back = Sim.Text(id);
        var backOk = Ok();
        Check("basics.name-string", backOk && back == expectedName && LookupIs(NameKind.String, expectedName, id), "String name_of and lookup disagree");
        entries |= bit;
        if (entries == 3) {
            Mark("basics.ini-entry");
        }
    }

    /** `Bench.Key=Bench,7` on `[BFRT]`. */
    public static void IniKey(EventRecord record)
    {
        if (FinaleStarted()) {
            return;
        }
        var value = record.IniValue;
        var valueOk = Ok();
        var section = Rules.TechnoType(KEY_SECTION);
        var name = record.SectionName;
        var named = Ok() && name.ToLowerInvariant() == KEY_SECTION.ToLowerInvariant();
        Check("basics.ini-key", valueOk && value == KEY_VALUE && !record.IsGeneral && section != Refs.None && section == record.Subject && named, "the IniKey record reads wrong");
    }

    public static void RaiseEvent()
    {
        var a = unitA;
        var @event = benchEvent;
        if (@event < 0 || !Alive(a)) {
            return;
        }
        if (Actions.RaiseEvent(@event, a, Refs.None, 77, 88) != Vera20k.Status.Ok) {
            BenchFail("basics.module-event", "RaiseEvent failed");
        }
    }

    public static void ModuleEvent(EventRecord record)
    {
        if (FinaleStarted()) {
            return;
        }
        Check("basics.module-event", record.Id == benchEvent && record.Subject == unitA && record.Value == 77 && record.Value2 == 88, "the module event's record reads wrong");
    }

    // ---------------------------------------------- Properties past the first set
    /**
     * A type's `Name` round trip (string ID, `nameOf`, `lookup(String)`), and
     * TechnoType `Points`: the rules' `Points=` where the merged text holds
     * it, and a `Types` query on the value finds the type.
     */
    public static void TypeNameAndPoints()
    {
        var mtnk = TankType();
        if (mtnk == Refs.None) {
            BenchFail("basics.type-name", "MTNK does not resolve");
            return;
        }
        var id = GetOr(mtnk, Prop.Name, 0);
        bool named = false;
        if (id > 0) {
            var name = NameOrNull(NameKind.String, (int)id);
            named = name != null && name == UnitNames.GrizzlyTank;
        }
        Check("basics.type-name", named && LookupIs(NameKind.String, UnitNames.GrizzlyTank, (int)id) && Is(mtnk, Prop.Name, id), "a type's Name does not round-trip");
        var points = Sim.Get(mtnk, Prop.Points);
        if (!Ok()) {
            BenchFail("basics.points", "Points does not read");
            return;
        }
        var rulesText = Rules.Get(UnitNames.GrizzlyTank, RulesKeys.Points);
        var haveRules = Ok();
        var rules = Ini.Int(rulesText, 0);
        haveRules = haveRules && Ok();
        var found = Query.Types(mtnk).Where(Prop.Points, Op.Eq, points).Page(OUT1, 0);
        var hit = Ok() && found.Count == 1 && OUT1[0] == mtnk;
        Check("basics.points", points >= 0 && hit && (!haveRules || rules == points), "Points differs from the rules");
    }

    /** The global `GameMode`: 0 without a multiplayer mode, else a string the engine holds. */
    public static void GameMode()
    {
        var id = Sim.Get(Refs.Global, Prop.GameMode);
        if (!Ok()) {
            BenchFail("basics.game-mode", "GameMode does not read");
            return;
        }
        bool good = id == 0;
        if (!good) {
            var mode = NameOrNull(NameKind.String, (int)id);
            good = mode != null && mode.Length > 0 && LookupIs(NameKind.String, mode, (int)id);
        }
        Check("basics.game-mode", good, "GameMode is not a held string");
    }

    /** `find` scope 3: every TechnoType for the wildcard, page by page, and a `Category` clause that keeps MTNK among the vehicles. */
    public static void FindTypes()
    {
        var mtnk = TankType();
        if (mtnk == Refs.None) {
            return;
        }
        var @out = OUT64;
        var total = 0;
        var vehicles = 0;
        long after = 0;
        bool hasTank = false;
        var all = Query.Types(Types.Any(NameKind.TechnoType));
        while (true) {
            var page = all.Page(@out, after);
            if (!Ok()) {
                BenchFail("basics.find-types", "a Types page failed");
                return;
            }
            total += page.Count;
            if (page.Next == 0) {
                break;
            }
            after = page.Next;
        }
        var query = Query.Types(Types.Any(NameKind.TechnoType)).Where(Prop.Category, Op.Eq, (long)Category.Vehicle);
        after = 0;
        while (true) {
            var page = query.Page(@out, after);
            if (!Ok()) {
                BenchFail("basics.find-types", "a Types page failed");
                return;
            }
            vehicles += page.Count;
            hasTank = hasTank || Holds(@out, page.Count, mtnk);
            if (page.Next == 0) {
                break;
            }
            after = page.Next;
        }
        Check("basics.find-types", hasTank && vehicles > 0 && vehicles < total, "the Types search is wrong");
    }

    /**
     * `Buildable` for the enemy (a computer house: CanBuild passes, the
     * requirements and prerequisites decide): some type it can build, and the
     * other sides' battle labs, which it cannot.
     */
    public static void BuildablePoll()
    {
        var some = Query.Types(Types.Any(NameKind.TechnoType)).SeenBy(Enemy()).Where(Prop.Buildable, Op.Eq, 1).Page(OUT8, 0);
        if (!Ok() || some.Count == 0) {
            return;
        }
        var labs = 0;
        var refused = 0;
        string[] names = [BuildingNames.AlliedBattleLab, BuildingNames.SovietBattleLab, BuildingNames.YuriBattleLab];
        for (var i = 0; i < names.Length; i++) {
            var lab = Rules.TechnoType(names[i]);
            if (lab == Refs.None) {
                continue;
            }
            labs++;
            var no = Query.Types(lab).SeenBy(Enemy()).Where(Prop.Buildable, Op.Eq, 0).First();
            if (no == lab) {
                refused++;
            }
        }
        var plain = Fails(unitA, Prop.Buildable, Vera20k.Status.Unsupported);
        // At least two of the three labs belong to another side.
        Check("basics.buildable", labs == 3 && refused >= 2 && plain, "Buildable read wrong");
    }

    /** `NearbyEnemyCount` of A rises by one for an enemy made beside it and falls back once that one is removed, all within this frame. */
    public static void NearbyEnemies()
    {
        var a = unitA;
        var cell = Sim.Get(a, Prop.Cell);
        if (!Ok()) {
            BenchFail("basics.nearby-enemies", "unit A is missing");
            return;
        }
        var before = Sim.Get(a, Prop.NearbyEnemyCount);
        if (!Ok()) {
            BenchFail("basics.nearby-enemies", "NearbyEnemyCount does not read");
            return;
        }
        var near = Spawn(Offset(cell, 1, 1), UnitNames.RhinoTank, Enemy());
        if (near == Refs.None) {
            BenchFail("basics.nearby-enemies", "no enemy could be made beside A");
            return;
        }
        var withIt = Is(a, Prop.NearbyEnemyCount, before + 1);
        Actions.Remove(near);
        var after = Is(a, Prop.NearbyEnemyCount, before);
        Check("basics.nearby-enemies", withIt && after, "NearbyEnemyCount does not follow the enemy");
    }

    /** A player MTNK with a `Cloakable` modifier, apart from the others. */
    public static void CloakStart()
    {
        var c = Spawn(Offset(Arena(BASICS), -3, 3), UnitNames.GrizzlyTank, Player());
        if (c == Refs.None) {
            BenchFail("basics.cloaked", "no cloaker could be made");
            return;
        }
        cloaker = c;
        bool good = Is(c, Prop.Cloaked, 0);
        if (good) {
            Modifier.Create(c, Prop.Cloakable, ModifierOp.Override, 1, -1, 0, 97);
            good = Ok();
        }
        if (!good) {
            BenchFail("basics.cloaked", "the cloaker starts wrong");
        }
    }

    /** Until the cloaker reads cloaked, then `ForceDecloak` until it reads 0 again; removed when done or at the `last` poll. */
    public static void CloakPoll(bool last)
    {
        var c = cloaker;
        if (!Alive(c)) {
            return;
        }
        if (!cloakSeen) {
            if (Is(c, Prop.Cloaked, 1)) {
                cloakSeen = true;
                Modifier.Create(c, Prop.ForceDecloak, ModifierOp.Override, 1, -1, 0, 96);
                if (!Ok()) {
                    BenchFail("basics.cloaked", "ForceDecloak could not be added");
                }
            }
        }
        else {
            if (Is(c, Prop.Cloaked, 0)) {
                Mark("basics.cloaked");
                Actions.Remove(c);
                return;
            }
        }
        if (last) {
            Actions.Remove(c);
        }
    }

    /** A player MTNK beside an enemy HTNK (weapons off, so it does not fight back), ordered to attack it. */
    public static void TargetStart()
    {
        var spot = Offset(Arena(BASICS), 3, 6);
        var s = Spawn(spot, UnitNames.GrizzlyTank, Player());
        if (s == Refs.None) {
            BenchFail("basics.target-in-range", "no shooter could be made");
            return;
        }
        shooter = s;
        var at = Sim.Get(s, Prop.Cell);
        if (!Ok()) {
            at = spot;
        }
        var f = Spawn(Offset(at, 2, 0), UnitNames.RhinoTank, Enemy());
        if (f == Refs.None) {
            BenchFail("basics.target-in-range", "no target could be made");
            return;
        }
        foe = f;
        Modifier.Create(f, Prop.DisableWeapons, ModifierOp.Override, 1, -1, 0, 99);
        var idle = Is(s, Prop.TargetInRange, 0) && Is(s, Prop.CanFireAtTarget, 0);
        if (!idle) {
            BenchFail("basics.target-in-range", "a shooter without a target reads one");
        }
        Actions.SetMissionOn(s, Mission.Attack, f);
    }

    /**
     * Until the foe is the shooter's target (ordered again every 15 frames):
     * then it reads in range, out of range while a `WeaponRangeMultiplier`
     * override shrinks the weapon to nothing, and in range again once that is
     * removed (all in one frame); the shooter can fire at some poll. Both are
     * removed when done or at the `last` poll.
     */
    public static void TargetPoll(long step, bool last)
    {
        var s = shooter;
        var f = foe;
        if (!Alive(s) || !Alive(f)) {
            return;
        }
        if (!Is(s, Prop.Target, f)) {
            if (step % 15 == 0) {
                Actions.SetMissionOn(s, Mission.Attack, f);
            }
        }
        else {
            if (!Marked("basics.target-in-range") && Is(s, Prop.TargetInRange, 1)) {
                var m = Modifier.Create(s, Prop.WeaponRangeMultiplier, ModifierOp.Override, 1, -1, 0, 95);
                if (Ok()) {
                    var @out = Is(s, Prop.TargetInRange, 0) && Is(s, Prop.CanFireAtTarget, 0);
                    var gone = Modifier.Remove(m) == Vera20k.Status.Ok;
                    Check("basics.target-in-range", @out && gone && Is(s, Prop.TargetInRange, 1), "TargetInRange does not follow the weapon's range");
                }
            }
            if (Marked("basics.target-in-range") && Is(s, Prop.CanFireAtTarget, 1)) {
                Mark("basics.can-fire");
            }
        }
        if (last || Marked("basics.can-fire")) {
            Actions.Remove(s);
            Actions.Remove(f);
        }
    }

    /**
     * A war factory of the player's own, ordered to Unload once built up
     * (again every 30 frames): Mission_Unload's factory arm opens its door
     * whether or not a product waits. Its door reads shut first, then open; a
     * tank has no door.
     */
    public static void DoorPoll(long step)
    {
        var factory = warFactory;
        if (factory == Refs.None) {
            var spot = Offset(Arena(BASICS), -6, 6);
            string[] names = [BuildingNames.AlliedWarFactory, BuildingNames.SovietWarFactory, BuildingNames.YuriWarFactory];
            for (var i = 0; i < names.Length; i++) {
                var made = Spawn(spot, names[i], Player());
                if (made != Refs.None) {
                    factory = made;
                    break;
                }
            }
            // A busy patch of ground can clear before the next placement attempt.
            if (factory == Refs.None) {
                return;
            }
            warFactory = factory;
        }
        if (!Alive(factory)) {
            return;
        }
        var door = Sim.Get(factory, Prop.DoorOpen);
        if (!Ok()) {
            BenchFail("basics.door-open", "the war factory has no door");
            return;
        }
        if (door == 0) {
            doorShut = true;
            if (step % 30 == 0 && Is(factory, Prop.UnderConstruction, 0)) {
                Techno.SetMission(factory, Mission.Unload);
            }
        }
        else {
            if (door == 1 && doorShut) {
                Check("basics.door-open", Fails(unitA, Prop.DoorOpen, Vera20k.Status.Unsupported), "a tank reads a door");
                Actions.Remove(factory);
            }
        }
    }

    public static void Initialize()
    {
    }
}
