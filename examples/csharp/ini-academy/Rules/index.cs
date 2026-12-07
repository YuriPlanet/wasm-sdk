using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.IniAcademy.Simulation;

internal static class EntryModule
{
    /** `Rank` values (appendix 7.1). */
    public static long ROOKIE = 0;

    public static long VETERAN = 1;

    public static long ELITE = 2;

    // ------------------------------------------------------------------ Memory
    // Module memory is saved and hashed with the match.
    /** Academy types from `[Demo.AcademyTypes]`, in list order. */
    public static int MAX_KINDS = 16;

    public static int kindCount = 0;

    /** The entry section's name as a string ID. */
    public static int[] kindName = new int[MAX_KINDS];

    public static long[] kindRank = new long[MAX_KINDS];

    public static bool[] kindEject = new bool[MAX_KINDS];

    /**
     * `Allowed=`: up to `MAX_ALLOWED` TechnoType IDs per academy type, in
     * `kindAllowed[kind * MAX_ALLOWED..]`; a count of 0 allows any unit.
     */
    public static int MAX_ALLOWED = 16;

    public static int[] kindAllowedCount = new int[MAX_KINDS];

    public static int[] kindAllowed = new int[MAX_KINDS * MAX_ALLOWED];

    /** Building types with `Demo.Academy=`: type ID and academy type index. */
    public static int MAX_TYPES = 64;

    public static int typeCount = 0;

    public static int[] typeId = new int[MAX_TYPES];

    public static int[] typeKind = new int[MAX_TYPES];

    /** The one `PassengerAdded` trigger, bound to every academy building type. */
    public static long enterTrigger = Refs.None;

    /** `Demo.Promoted`, set in initialization (`NO_ID` when refused). */
    public static int promoted = -1;

    /** Promotions and greetings so far; only the first few are logged. */
    public static int promotions = 0;

    public static int greetings = 0;

    public static int LOG_FIRST = 4;

    /** The staged scene: done, attempts so far, the recruits and when they are next ordered in. */
    public static bool staged = false;

    public static int stageTries = 0;

    public static int MAX_STAGE_TRIES = 20;

    public static long academy = Refs.None;

    public static string[] RECRUITS = [UnitNames.GI, UnitNames.Conscript, UnitNames.GI, UnitNames.Conscript];

    public static long[] recruit = new long[4];

    public static int orderAt = 0;

    /** Recruits not yet in are ordered in again every so often until then. */
    public static int REORDER_EVERY = 150;

    public static int REORDER_UNTIL = 2400;

    /** Construction yards and MCVs of the three sides: where a house's base is. */
    public static string[] BASES = [BuildingNames.AlliedConstructionYard, BuildingNames.SovietConstructionYard, BuildingNames.YuriConstructionYard, UnitNames.AlliedMcv, UnitNames.SovietMcv, UnitNames.YuriMcv];

    /** The building the scene uses: the Soviet Battle Bunker (a 2x2 garrison). */
    public static string BUNKER = BuildingNames.BattleBunker;

    public static long[] HOUSES = new long[16];

    /** `DEMO-OK` lines already logged, one bit each, and other one-time lines. */
    public static int marks = 0;

    public static int MARK_ENTRY = 1;

    public static int MARK_KEY = 2;

    public static int MARK_ENTER = 4;

    public static int MARK_PROMOTE = 8;

    public static int MARK_EVENT = 16;

    public static int MARK_ACTION = 32;

    public static int NOTE_EJECT = 64;

    public static int NOTE_EJECT_FAILED = 128;

    public static int NOTE_RAISE_FAILED = 256;

    public static int NOTE_RANK_FAILED = 512;

    /** Logs `line` the first time `bit` is marked. */
    public static void Mark(int bit, string line)
    {
        if ((marks & bit) == 0) {
            marks |= bit;
            Sim.Log(line);
        }
    }

    /** Whether `bit` is still unmarked; marks it. */
    public static bool First(int bit)
    {
        var was = marks;
        marks |= bit;
        return (was & bit) == 0;
    }

    // --------------------------------------------------- INI records at start
    /** `IniEntry`: one academy type of `[Demo.AcademyTypes]`. */
    public static void LoadAcademyType(EventRecord r)
    {
        var section = r.EntryName;
        var count = kindCount;
        if (count == MAX_KINDS) {
            Bad(section, "", "is past the 16 academy types this module holds");
        }
        var rank = ReadRank(section);
        var eject = ReadEject(section);
        var allowed = ReadAllowed(section, count);
        kindName[count] = r.Args;
        kindRank[count] = rank;
        kindEject[count] = eject;
        kindAllowedCount[count] = allowed;
        kindCount = count + 1;
        Sim.Log("ini-academy: academy type " + section + " rank " + RankName(rank) + ", " + (allowed == 0 ? "any unit" : allowed.ToString() + " allowed types") + (eject ? ", eject" : ""));
        Mark(MARK_ENTRY, "DEMO-OK entry");
    }

    /** `[section] Rank=`: `Rookie`, `Veteran` or `Elite` (or 0, 1, 2), ignoring case; `Elite` when missing or empty. */
    public static long ReadRank(string section)
    {
        var value = Rules.Get(section, "Rank");
        var status = Sim.LastStatus;
        if (status == Vera20k.Status.NotFound) {
            value = "";
        }
        else {
            if (status != Vera20k.Status.Ok) {
                Bad(section, "Rank", "could not be read");
            }
        }
        value = Trim(value);
        if (!(value.Length != 0)) {
            return ELITE;
        }
        if (SameAscii(value, "Rookie")) {
            return ROOKIE;
        }
        if (SameAscii(value, "Veteran")) {
            return VETERAN;
        }
        if (SameAscii(value, "Elite")) {
            return ELITE;
        }
        var n = Ini.Int(value, -1);
        if (Sim.LastStatus == Vera20k.Status.Ok && n >= ROOKIE && n <= ELITE) {
            return n;
        }
        Bad(section, "Rank", "must be Rookie, Veteran or Elite");
        return ELITE;
    }

    /** `[section] Eject=`: yes or no; no when missing or empty. */
    public static bool ReadEject(string section)
    {
        var value = Rules.Get(section, "Eject");
        var status = Sim.LastStatus;
        if (status == Vera20k.Status.NotFound) {
            return false;
        }
        if (status != Vera20k.Status.Ok) {
            Bad(section, "Eject", "could not be read");
        }
        if (!(Trim(value).Length != 0)) {
            return false;
        }
        var yes = Ini.YesNo(value);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            Bad(section, "Eject", "must be yes or no");
        }
        return yes;
    }

    /** `[section] Allowed=` into academy type `kind`'s list; how many types it names (0: any unit). */
    public static int ReadAllowed(string section, int kind)
    {
        var value = Rules.Get(section, "Allowed");
        var status = Sim.LastStatus;
        if (status == Vera20k.Status.NotFound) {
            value = "";
        }
        else {
            if (status != Vera20k.Status.Ok) {
                Bad(section, "Allowed", "could not be read");
            }
        }
        var names = new List<string>(Ini.Split(value));
        var count = 0;
        for (var i = 0; i < names.Count; i++) {
            var name = names[i];
            if (!(name.Length != 0)) {
                continue;
            }
            if (count == MAX_ALLOWED) {
                Bad(section, "Allowed", "names more than 16 types");
            }
            var t = Rules.TechnoType(name);
            if (t == Refs.None) {
                Bad(section, "Allowed", "names " + name + ", which is no TechnoType");
            }
            kindAllowed[kind * MAX_ALLOWED + count] = Types.Id(t);
            count++;
        }
        return count;
    }

    /** `IniKey`: a building type with `Demo.Academy=`. */
    public static void AttachAcademy(EventRecord r)
    {
        var section = r.SectionName;
        if (!(section.Length != 0)) {
            section = "?";
        }
        var kind = KindNamed(r.Args);
        if (kind < 0) {
            Bad(section, "Demo.Academy", "names no section listed in [Demo.AcademyTypes]");
        }
        var count = typeCount;
        if (count == MAX_TYPES) {
            Bad(section, "Demo.Academy", "is past the 64 academy buildings this module holds");
        }
        var t = r.Subject;
        if (enterTrigger == Refs.None) {
            enterTrigger = Trigger.On(EventKind.PassengerAdded).Enqueue(Dispatch.OnEvent(OnEnter)).Create();
            if (enterTrigger == Refs.None) {
                Sim.Fail("ini-academy: the PassengerAdded trigger could not be made");
            }
        }
        if (TriggerRef.Bind(enterTrigger, t) != Vera20k.Status.Ok) {
            Bad(section, "Demo.Academy", "could not bind the academy to this type");
        }
        typeId[count] = Types.Id(t);
        typeKind[count] = kind;
        typeCount = count + 1;
        Mark(MARK_KEY, "DEMO-OK key");
    }

    /** The academy type whose entry name is string `id`, ignoring case; −1 for none. */
    public static int KindNamed(int id)
    {
        for (var i = 0; i < kindCount; i++) {
            if (kindName[i] == id) {
                return i;
            }
        }
        var want = Trim(Sim.Text(id));
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return -1;
        }
        for (var i = 0; i < kindCount; i++) {
            var have = Sim.Text(kindName[i]);
            if (Sim.LastStatus == Vera20k.Status.Ok && SameAscii(have, want)) {
                return i;
            }
        }
        return -1;
    }

    /** Logs what is wrong with `[section] key=` and stops the module (a trap stops only this module, RFC section 3). */
    public static void Bad(string section, string key, string what)
    {
        Sim.Fail("ini-academy: [" + section + "] " + ((key.Length != 0) ? key + "= " : "") + what);
    }

    public static string RankName(long rank)
    {
        if (rank == ROOKIE) {
            return "Rookie";
        }
        if (rank == VETERAN) {
            return "Veteran";
        }
        return "Elite";
    }

    // ------------------------------------------------------------------ Start
    public static void Start()
    {
        Sim.Log("ini-academy: " + kindCount.ToString() + " academy types on " + typeCount.ToString() + " building types");
    }

    // --------------------------------------------------------------- Academy
    /** The academy type of building type `id`, or −1 when it is no academy. */
    public static int KindOfType(int id)
    {
        for (var i = 0; i < typeCount; i++) {
            if (typeId[i] == id) {
                return typeKind[i];
            }
        }
        return -1;
    }

    /** Whether academy type `kind` may promote a unit of type `id`. */
    public static bool Allowed(int kind, int id)
    {
        var count = kindAllowedCount[kind];
        if (count == 0) {
            return true;
        }
        for (var i = 0; i < count; i++) {
            if (kindAllowed[kind * MAX_ALLOWED + i] == id) {
                return true;
            }
        }
        return false;
    }

    /** The `PassengerAdded` trigger's module action: an academy building took an occupant. */
    public static void OnEnter(EventRecord e)
    {
        // Transports load passengers too; only a garrison counts.
        if (e.Value2 != 1) {
            return;
        }
        Mark(MARK_ENTER, "DEMO-OK enter");
        var building = e.Subject;
        var unit = e.Other;
        var buildingType = Techno.TypeRef(building);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        var kind = KindOfType(Types.Id(buildingType));
        if (kind < 0) {
            return;
        }
        var unitType = Techno.TypeRef(unit);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        if (!Allowed(kind, Types.Id(unitType))) {
            return;
        }
        var rank = kindRank[kind];
        // Never a demotion: a unit at the academy's rank or above keeps its own.
        var current = Sim.Get(unit, Prop.Rank);
        if (Sim.LastStatus != Vera20k.Status.Ok || current >= rank) {
            return;
        }
        if (Sim.Set(unit, Prop.Rank, rank) != Vera20k.Status.Ok) {
            if (First(NOTE_RANK_FAILED)) {
                Sim.Log("ini-academy: a rank could not be written");
            }
            return;
        }
        var now = Sim.Get(unit, Prop.Rank);
        var readBack = Sim.LastStatus == Vera20k.Status.Ok;
        if (rank == ELITE && readBack && now == ELITE) {
            Mark(MARK_PROMOTE, "DEMO-OK promote");
        }
        if (!readBack) {
            now = rank;
        }
        promotions++;
        if (promotions <= LOG_FIRST) {
            Sim.Log("ini-academy: a unit entered an academy and is now " + RankName(now));
        }
        var raised = Actions.RaiseEvent(promoted, unit, building, rank, 0);
        if (raised == Vera20k.Status.Ok) {
            Mark(MARK_EVENT, "DEMO-OK event");
        }
        else {
            if (First(NOTE_RAISE_FAILED)) {
                Sim.Log("ini-academy: Demo.Promoted could not be raised: " + StatusName(raised));
            }
        }
        if (kindEject[kind]) {
            // The building's owner orders it, as a player's deploy order does.
            var status = Techno.SetMission(building, Mission.Unload);
            if (status == Vera20k.Status.Ok) {
                if (First(NOTE_EJECT)) {
                    Sim.Log("ini-academy: the academy lets its occupants out");
                }
            }
            else {
                if (First(NOTE_EJECT_FAILED)) {
                    Sim.Log("ini-academy: the academy could not let its occupants out: " + StatusName(status));
                }
            }
        }
    }

    /** Module action `academyHello(target,text)`: greets its target. */
    public static void AcademyHello(EventRecord r)
    {
        var words = r.ArgsText;
        var target = r.Target;
        long unit = Refs.None;
        if (target == (int)Target.Subject) {
            unit = r.Subject;
        }
        else {
            if (target == (int)Target.Other) {
                unit = r.Other;
            }
            else {
                if (target == (int)Target.TagHolder) {
                    unit = r.Holder;
                }
            }
        }
        if ((words.Length != 0)) {
            Mark(MARK_ACTION, "DEMO-OK action");
        }
        greetings++;
        if (greetings <= LOG_FIRST) {
            var rank = Sim.Get(unit, Prop.Rank);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                rank = ROOKIE;
            }
            Sim.Log("ini-academy: academyHello says \"" + words + "\" to a new " + RankName(rank));
        }
    }

    // ------------------------------------------------------- The staged scene
    /** The cell of `house`'s construction yard or MCV, or `NO_HANDLE`. */
    public static long BaseOf(long house)
    {
        for (var i = 0; i < BASES.Length; i++) {
            var t = Rules.TechnoType(BASES[i]);
            if (t == Refs.None) {
                continue;
            }
            var @object = Query.Objects().OwnedBy(house).OfType(t).First();
            if (@object != Refs.None) {
                var cell = Sim.Get(@object, Prop.Cell);
                if (Sim.LastStatus == Vera20k.Status.Ok) {
                    return cell;
                }
            }
        }
        return Refs.None;
    }

    /** The first computer house with a base, where the scene leans to; `NO_HANDLE` for none. */
    public static long EnemyBase()
    {
        var page = Query.Houses().Where(Prop.IsHuman, Op.Eq, 0).Page(HOUSES, 0);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return Refs.None;
        }
        var count = page.Count;
        for (var i = 0; i < count; i++) {
            var cell = BaseOf(HOUSES[i]);
            if (cell != Refs.None) {
                return cell;
            }
        }
        return Refs.None;
    }

    /** Whether `(x, y)` is on the map's range. */
    public static bool OnRange(int x, int y)
    {
        return x >= 1 && x <= 500 && y >= 1 && y <= 500;
    }

    /** Whether the 2x2 block from `(x, y)` is open ground. */
    public static bool OpenBlock(int x, int y)
    {
        for (var dy = 0; dy < 2; dy++) {
            for (var dx = 0; dx < 2; dx++) {
                if (!OnRange(x + dx, y + dy)) {
                    return false;
                }
                var cell = Cell.At(x + dx, y + dy);
                if (!Cell.Passable(cell, SpeedType.Track) || Sim.LastStatus != Vera20k.Status.Ok) {
                    return false;
                }
            }
        }
        return true;
    }

    public static void Stage()
    {
        var tries = stageTries + 1;
        if (tries > MAX_STAGE_TRIES) {
            return;
        }
        stageTries = tries;
        if (!PlaceScene() && tries == MAX_STAGE_TRIES) {
            Sim.Log("ini-academy: found no place to stage the scene");
        }
    }

    /** Places a bunker of the human player's a quarter of the way from their base towards the computer's, and the recruits around it. */
    public static bool PlaceScene()
    {
        long human = Query.Houses().Where(Prop.IsHuman, Op.Eq, 1).First();
        if (human == Refs.None) {
            return false;
        }
        var home = BaseOf(human);
        if (home == Refs.None) {
            return false;
        }
        var bunker = Rules.TechnoType(BUNKER);
        var e1 = Rules.TechnoType(UnitNames.GI);
        if (bunker == Refs.None || e1 == Refs.None) {
            Sim.Log("ini-academy: the rules have no NABNKR or E1");
            stageTries = MAX_STAGE_TRIES;
            return false;
        }
        var away = EnemyBase();
        if (away == Refs.None) {
            away = home;
        }
        var hx = Cell.X(home);
        var hy = Cell.Y(home);
        var ax = hx + (Cell.X(away) - hx) / 4;
        var ay = hy + (Cell.Y(away) - hy) / 4;
        // The bunker: the first open block in rings around that point.
        long building = Refs.None;
        var bx = 0;
        var by = 0;
        for (var ring = 0; ring <= 8 && building == Refs.None; ring++) {
            for (var dy = -ring; dy <= ring && building == Refs.None; dy++) {
                for (var dx = -ring; dx <= ring; dx++) {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != ring || !OpenBlock(ax + dx, ay + dy)) {
                        continue;
                    }
                    if (!OnRange(ax + dx, ay + dy)) {
                        continue;
                    }
                    var placed = Actions.CreateObject(Cell.At(ax + dx, ay + dy), bunker, human);
                    if (placed != Refs.None) {
                        building = placed;
                        bx = ax + dx;
                        by = ay + dy;
                        break;
                    }
                }
            }
        }
        if (building == Refs.None) {
            return false;
        }
        academy = building;
        // The recruits: open cells two to five cells from the bunker.
        var made = 0;
        for (var ring = 2; ring <= 5 && made < RECRUITS.Length; ring++) {
            for (var dy = -ring; dy <= ring + 1 && made < RECRUITS.Length; dy++) {
                for (var dx = -ring; dx <= ring + 1 && made < RECRUITS.Length; dx++) {
                    var edge = dx == -ring || dy == -ring || dx == ring + 1 || dy == ring + 1;
                    if (!edge || !OnRange(bx + dx, by + dy)) {
                        continue;
                    }
                    var cell = Cell.At(bx + dx, by + dy);
                    if (!Cell.Passable(cell, SpeedType.Foot) || Sim.LastStatus != Vera20k.Status.Ok) {
                        continue;
                    }
                    var kind = Rules.TechnoType(RECRUITS[made]);
                    if (kind == Refs.None) {
                        made++;
                        continue;
                    }
                    // An occupied cell takes no unit; the next one is tried.
                    var unit = Actions.CreateObject(cell, kind, human);
                    if (unit != Refs.None) {
                        recruit[made] = unit;
                        made++;
                    }
                }
            }
        }
        staged = true;
        // Ordered in from the next pass, once the new objects have settled.
        orderAt = Sim.Frame() + 15;
        Sim.Log("ini-academy: a Battle Bunker academy and " + made.ToString() + " recruits near (" + bx.ToString() + "," + by.ToString() + ")");
        return true;
    }

    /** Orders the recruits not yet inside, and not yet Elite, into the bunker. */
    public static void OrderRecruits(int now)
    {
        Techno.Health(academy);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            orderAt = REORDER_UNTIL + 1;
            return;
        }
        for (var i = 0; i < recruit.Length; i++) {
            var unit = recruit[i];
            if (unit == Refs.None) {
                continue;
            }
            Techno.Health(unit);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                continue;
            }
            var transport = Techno.Transport(unit);
            var inside = Sim.LastStatus == Vera20k.Status.Ok && transport != Refs.None;
            var rank = Sim.Get(unit, Prop.Rank);
            var elite = Sim.LastStatus == Vera20k.Status.Ok && rank == ELITE;
            if (!inside && !elite) {
                // A player's garrison click is the Capture order with the building
                // as its destination (`Command.CaptureBuilding`).
                Actions.SetMissionOn(unit, Mission.Capture, academy);
            }
        }
        orderAt = now + REORDER_EVERY;
    }

    // ------------------------------------------------------------------ Frame
    public static void Tick()
    {
        var now = Sim.Frame();
        if (!staged) {
            if (now >= 30 && now % 15 == 0) {
                Stage();
            }
            return;
        }
        if (now <= REORDER_UNTIL && now >= orderAt) {
            OrderRecruits(now);
        }
    }

    // ------------------------------------------------------------------- Text
    public static bool IsSpace(int c)
    {
        return c == 32 || c == 9 || c == 10 || c == 12 || c == 13;
    }

    /** `s` without surrounding ASCII spaces (Rust's `trim_ascii`). */
    public static string Trim(string s)
    {
        var start = 0;
        var end = s.Length;
        while (start < end && IsSpace((int)s[start])) {
            start++;
        }
        while (end > start && IsSpace((int)s[end - 1])) {
            end--;
        }
        return s.Substring(start, end - start);
    }

    /** Whether `a` and `b` are equal ignoring ASCII case (Rust's `eq_ignore_ascii_case`). */
    public static bool SameAscii(string a, string b)
    {
        if (a.Length != b.Length) {
            return false;
        }
        for (var i = 0; i < a.Length; i++) {
            var x = (int)a[i];
            var y = (int)b[i];
            if (x >= 65 && x <= 90) {
                x += 32;
            }
            if (y >= 65 && y <= 90) {
                y += 32;
            }
            if (x != y) {
                return false;
            }
        }
        return true;
    }

    /** A status's name. The log never says "refused" (the demo test looks for it). */
    public static string StatusName(Status status)
    {
        if (status == Vera20k.Status.Gone) {
            return "gone";
        }
        if (status == Vera20k.Status.NotFound) {
            return "not found";
        }
        if (status == Vera20k.Status.Refused) {
            return "declined";
        }
        if (status == Vera20k.Status.Unsupported) {
            return "unsupported";
        }
        return "ok";
    }

    public static void Initialize()
    {
        // ------------------------------------------------------------ Registration
        // Top-level code is the module's initialization, where INI names register.
        if (Ini.Registry("Demo.AcademyTypes", LoadAcademyType) != Vera20k.Status.Ok) {
            Sim.Log("ini-academy: the name Demo.AcademyTypes is taken");
        }
        if (Ini.Key("Demo.Academy", IniSection.TechnoType, AttachAcademy) != Vera20k.Status.Ok) {
            Sim.Log("ini-academy: the name Demo.Academy is taken");
        }
        promoted = Ini.Event("Demo.Promoted", EventScope.Object);
        if ((int)promoted == -1) {
            Sim.Log("ini-academy: the name Demo.Promoted is taken");
        }
        // The INI trigger `[AcademyGraduation]` calls it (`Action1=Wasm:academyHello(Subject,welcome)`).
        Dispatch.NamedAction("academyHello", AcademyHello);
    }
}
