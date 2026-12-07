using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.IniShield.Simulation;

internal static class EntryModule
{
    // ------------------------------------------------------------------ Memory
    // Module memory is saved and hashed with the match.
    /** Shield types from `[Demo.ShieldTypes]`, in list order. */
    public static int MAX_KINDS = 16;

    public static int kindCount = 0;

    /** The entry section's name as a string ID. */
    public static int[] kindName = new int[MAX_KINDS];

    public static int[] kindStrength = new int[MAX_KINDS];

    public static int[] kindRegen = new int[MAX_KINDS];

    public static int[] kindDelay = new int[MAX_KINDS];

    /** TechnoTypes with `Demo.Shield=`: type ID and shield type index. */
    public static int MAX_TYPES = 64;

    public static int typeCount = 0;

    public static int[] typeId = new int[MAX_TYPES];

    public static int[] typeKind = new int[MAX_TYPES];

    /** The one `TakeDamage` decision trigger, bound to every shielded type. */
    public static long decideTrigger = Refs.None;

    /** `Demo.ShieldBroken`, set in initialization (`NO_ID` when refused). */
    public static int shieldBroken = -1;

    /** Live shields, one slot per object that has been hit (`NO_HANDLE` is a free slot). */
    public static int MAX_SHIELDS = 128;

    public static long[] shieldObject = new long[MAX_SHIELDS];

    public static int[] shieldKind = new int[MAX_SHIELDS];

    public static int[] shieldPoints = new int[MAX_SHIELDS];

    public static int[] shieldHit = new int[MAX_SHIELDS];

    /** Shields broken in a decision, raised as `Demo.ShieldBroken` in the next `onFrame`. */
    public static int MAX_PENDING = 32;

    public static int pendingCount = 0;

    public static long[] pending = new long[MAX_PENDING];

    /** Set once a decision absorbed damage (logged from `onFrame`). */
    public static bool absorbed = false;

    /** The staged fight: done, and attempts so far. */
    public static bool staged = false;

    public static int stageTries = 0;

    public static int MAX_STAGE_TRIES = 20;

    /** Construction yards and MCVs of the three sides: where a house's base is. */
    public static string[] BASES = [BuildingNames.AlliedConstructionYard, BuildingNames.SovietConstructionYard, BuildingNames.YuriConstructionYard, UnitNames.AlliedMcv, UnitNames.SovietMcv, UnitNames.YuriMcv];

    /** The fight, interleaved so enemies stand next to each other; `true` for the human player's units. */
    public static int ROSTER_LEN = 10;

    public static string[] ROSTER_TYPES = [UnitNames.GrizzlyTank, UnitNames.RhinoTank, UnitNames.GrizzlyTank, UnitNames.RhinoTank, UnitNames.GrizzlyTank, UnitNames.RhinoTank, UnitNames.GI, UnitNames.Conscript, UnitNames.GI, UnitNames.Conscript];

    public static bool[] ROSTER_OURS = [true, false, true, false, true, false, true, false, true, false];

    public static long[] ours = new long[ROSTER_LEN];

    public static long[] theirs = new long[ROSTER_LEN];

    public static long[] HOUSES = new long[16];

    /** `DEMO-OK` lines already logged, one bit each. */
    public static int marks = 0;

    public static int MARK_ENTRY = 1;

    public static int MARK_KEY = 2;

    public static int MARK_ABSORB = 4;

    public static int MARK_BROKEN = 8;

    public static int MARK_RESTORE = 16;

    /** Logs `line` the first time `bit` is marked. */
    public static void Mark(int bit, string line)
    {
        if ((marks & bit) == 0) {
            marks |= bit;
            Sim.Log(line);
        }
    }

    // --------------------------------------------------- INI records at start
    /** `IniEntry`: one shield type of `[Demo.ShieldTypes]`. */
    public static void LoadShieldType(EventRecord r)
    {
        var section = r.EntryName;
        var count = kindCount;
        if (count == MAX_KINDS) {
            Bad(section, "", "is past the 16 shield types this module holds");
        }
        var strength = ReadInt(section, "Strength", false, 0, 1, 1000000);
        var regen = ReadInt(section, "Regen", true, 0, 0, 1000000);
        var delay = ReadInt(section, "Delay", true, 0, 0, 1000000);
        kindName[count] = r.Args;
        kindStrength[count] = (int)strength;
        kindRegen[count] = (int)regen;
        kindDelay[count] = (int)delay;
        kindCount = count + 1;
        Sim.Log("ini-shield: shield type " + section + " strength " + strength.ToString() + ", regen " + regen.ToString() + ", delay " + delay.ToString());
        Mark(MARK_ENTRY, "DEMO-OK entry");
    }

    /** `IniKey`: a TechnoType with `Demo.Shield=`. */
    public static void AttachShield(EventRecord r)
    {
        var section = r.SectionName;
        if (!(section.Length != 0)) {
            section = "?";
        }
        var kind = KindNamed(r.Args);
        if (kind < 0) {
            Bad(section, "Demo.Shield", "names no section listed in [Demo.ShieldTypes]");
        }
        var count = typeCount;
        if (count == MAX_TYPES) {
            Bad(section, "Demo.Shield", "is past the 64 shielded types this module holds");
        }
        var t = r.Subject;
        if (decideTrigger == Refs.None) {
            decideTrigger = Trigger.On(EventKind.TakeDamage).Decide(Dispatch.OnDecision(Absorb)).Create();
            if (decideTrigger == Refs.None) {
                Sim.Fail("ini-shield: the TakeDamage decision trigger could not be made");
            }
        }
        if (TriggerRef.Bind(decideTrigger, t) != Vera20k.Status.Ok) {
            Bad(section, "Demo.Shield", "could not bind the shield to this type");
        }
        typeId[count] = Types.Id(t);
        typeKind[count] = kind;
        typeCount = count + 1;
        Mark(MARK_KEY, "DEMO-OK key");
    }

    /** The shield type whose entry name is string `id`, ignoring case; −1 for none. */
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

    /**
     * `[section] key` as a whole number in `min..=max`; `otherwise` when the
     * key is missing and `optional` (else it is required). Stops the module on
     * a bad value.
     */
    public static long ReadInt(string section, string key, bool optional, long otherwise, long min, long max)
    {
        var value = Rules.Get(section, key);
        var status = Sim.LastStatus;
        long n = 0;
        var good = false;
        if (status == Vera20k.Status.Ok) {
            n = Ini.Int(value, 0);
            good = Sim.LastStatus == Vera20k.Status.Ok;
        }
        else {
            if (status == Vera20k.Status.NotFound && optional) {
                n = otherwise;
                good = true;
            }
        }
        if (!good || n < min || n > max) {
            Sim.Fail("ini-shield: [" + section + "] " + key + "= must be a whole number from " + min.ToString() + " to " + max.ToString());
        }
        return n;
    }

    /** Logs what is wrong with `[section] key=` and stops the module (a trap stops only this module, RFC section 3). */
    public static void Bad(string section, string key, string what)
    {
        Sim.Fail("ini-shield: [" + section + "] " + ((key.Length != 0) ? key + "= " : "") + what);
    }

    // ------------------------------------------------------------------ Start
    public static void Start()
    {
        Sim.Log("ini-shield: " + kindCount.ToString() + " shield types on " + typeCount.ToString() + " unit types");
    }

    // --------------------------------------------------------------- Shields
    /** The shield type of TechnoType `id`, or −1 when it has none. */
    public static int KindOfType(int id)
    {
        for (var i = 0; i < typeCount; i++) {
            if (typeId[i] == id) {
                return typeKind[i];
            }
        }
        return -1;
    }

    /** `object`'s shield slot, made full when it has none; −1 when every slot is taken or its type has no shield. */
    public static int ShieldOf(long @object)
    {
        for (var i = 0; i < MAX_SHIELDS; i++) {
            if (shieldObject[i] == @object) {
                return i;
            }
        }
        var t = Techno.TypeRef(@object);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return -1;
        }
        var kind = KindOfType(Types.Id(t));
        if (kind < 0) {
            return -1;
        }
        for (var slot = 0; slot < MAX_SHIELDS; slot++) {
            if (shieldObject[slot] != Refs.None) {
                continue;
            }
            shieldObject[slot] = @object;
            shieldKind[slot] = kind;
            shieldPoints[slot] = kindStrength[kind];
            shieldHit[slot] = Sim.Frame();
            return slot;
        }
        return -1;
    }

    /** The `TakeDamage` decision: the shield takes the final damage first. Reads only, and writes module memory. */
    public static void Absorb(ref DecideRecord d)
    {
        var damage = d.Previous;
        if (damage <= 0) {
            return;
        }
        var victim = d.Event.Subject;
        var slot = ShieldOf(victim);
        if (slot < 0) {
            return;
        }
        shieldHit[slot] = Sim.Frame();
        var points = (long)shieldPoints[slot];
        if (points <= 0) {
            return;
        }
        var taken = Math.Min(points, damage);
        var left = points - taken;
        shieldPoints[slot] = (int)left;
        Decision.Set(ref d, damage - taken);
        absorbed = true;
        if (left == 0 && pendingCount < MAX_PENDING) {
            pending[pendingCount] = victim;
            pendingCount++;
        }
    }

    /** Raises `Demo.ShieldBroken` for the shields the decisions broke. */
    public static void RaiseBroken()
    {
        var count = pendingCount;
        pendingCount = 0;
        for (var i = 0; i < count; i++) {
            // `Gone` when the hit that broke the shield also killed the unit.
            if (Actions.RaiseEvent(shieldBroken, pending[i], Refs.None, 0, 0) == Vera20k.Status.Ok) {
                Mark(MARK_BROKEN, "DEMO-OK broken");
            }
        }
    }

    /** Every 15 frames: shields not hit for their `Delay=` regain `Regen=`; slots of dead objects are freed. */
    public static void Regenerate(int now)
    {
        for (var slot = 0; slot < MAX_SHIELDS; slot++) {
            var @object = shieldObject[slot];
            if (@object == Refs.None) {
                continue;
            }
            Techno.Health(@object);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                shieldObject[slot] = Refs.None;
                continue;
            }
            var kind = shieldKind[slot];
            var strength = kindStrength[kind];
            var points = shieldPoints[slot];
            if (points < strength && now - shieldHit[slot] >= kindDelay[kind]) {
                shieldPoints[slot] = Math.Min(points + kindRegen[kind], strength);
            }
        }
    }

    /** Module action `restoreShield(target,amount)`. */
    public static void RestoreShield(EventRecord r)
    {
        var amount = Ini.Int(r.ArgsText, 0);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            Sim.Log("ini-shield: restoreShield wants a whole number, as in restoreShield(Subject,40)");
            return;
        }
        Mark(MARK_RESTORE, "DEMO-OK restore");
        var target = r.Target;
        long @object = Refs.None;
        if (target == (int)Target.Subject) {
            @object = r.Subject;
        }
        else {
            if (target == (int)Target.Other) {
                @object = r.Other;
            }
            else {
                if (target == (int)Target.TagHolder) {
                    @object = r.Holder;
                }
                else {
                    return;
                }
            }
        }
        if (amount <= 0) {
            return;
        }
        Techno.Health(@object);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        var slot = ShieldOf(@object);
        if (slot < 0) {
            return;
        }
        var strength = (long)kindStrength[shieldKind[slot]];
        var points = (long)shieldPoints[slot];
        shieldPoints[slot] = (int)Math.Min(points + amount, strength);
    }

    // ------------------------------------------------------- The staged fight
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

    /** The first computer house with a base, or `NO_HANDLE`. */
    public static long EnemySide()
    {
        var page = Query.Houses().Where(Prop.IsHuman, Op.Eq, 0).Page(HOUSES, 0);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return Refs.None;
        }
        var count = page.Count;
        for (var i = 0; i < count; i++) {
            if (BaseOf(HOUSES[i]) != Refs.None) {
                return HOUSES[i];
            }
        }
        return Refs.None;
    }

    /** Creates the roster a quarter of the way from the human player's base towards the computer's, on passable cells in rings around that point, and sets each unit on an enemy. */
    public static void Stage()
    {
        var tries = stageTries + 1;
        if (tries > MAX_STAGE_TRIES) {
            return;
        }
        stageTries = tries;
        var placed = PlaceRoster();
        if (placed == 0 && tries == MAX_STAGE_TRIES) {
            Sim.Log("ini-shield: found no place to stage the fight");
        }
    }

    /** Places the roster; how many units it made once both sides have some. */
    public static int PlaceRoster()
    {
        long human = Query.Houses().Where(Prop.IsHuman, Op.Eq, 1).First();
        if (human == Refs.None) {
            return 0;
        }
        var enemy = EnemySide();
        if (enemy == Refs.None) {
            return 0;
        }
        var home = BaseOf(human);
        if (home == Refs.None) {
            return 0;
        }
        var away = BaseOf(enemy);
        if (away == Refs.None) {
            away = home;
        }
        var hx = Cell.X(home);
        var hy = Cell.Y(home);
        var ax = hx + (Cell.X(away) - hx) / 4;
        var ay = hy + (Cell.Y(away) - hy) / 4;
        var nOurs = 0;
        var nTheirs = 0;
        var next = 0;
        for (var ring = 0; ring <= 7 && next < ROSTER_LEN; ring++) {
            for (var dy = -ring; dy <= ring && next < ROSTER_LEN; dy++) {
                for (var dx = -ring; dx <= ring && next < ROSTER_LEN; dx++) {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != ring) {
                        continue;
                    }
                    var x = ax + dx;
                    var y = ay + dy;
                    if (x < 1 || x > 500 || y < 1 || y > 500) {
                        continue;
                    }
                    var cell = Cell.At(x, y);
                    if (!Cell.Passable(cell, SpeedType.Track) || Sim.LastStatus != Vera20k.Status.Ok) {
                        continue;
                    }
                    var kind = Rules.TechnoType(ROSTER_TYPES[next]);
                    if (kind == Refs.None) {
                        next++;
                        continue;
                    }
                    var allied = ROSTER_OURS[next];
                    // An occupied cell takes no unit; the next one is tried.
                    var unit = Actions.CreateObject(cell, kind, allied ? human : enemy);
                    if (unit != Refs.None) {
                        if (allied) {
                            ours[nOurs++] = unit;
                        }
                        else {
                            theirs[nTheirs++] = unit;
                        }
                        next++;
                    }
                }
            }
        }
        if (nOurs == 0 || nTheirs == 0) {
            return 0;
        }
        staged = true;
        for (var i = 0; i < nOurs; i++) {
            Actions.SetMissionOn(ours[i], Mission.Attack, theirs[i % nTheirs]);
        }
        for (var i = 0; i < nTheirs; i++) {
            Actions.SetMissionOn(theirs[i], Mission.Attack, ours[i % nOurs]);
        }
        Sim.Log("ini-shield: staged a fight of " + (nOurs + nTheirs).ToString() + " shielded units near (" + ax.ToString() + "," + ay.ToString() + ")");
        return nOurs + nTheirs;
    }

    // ------------------------------------------------------------------ Frame
    public static void Tick()
    {
        if (absorbed) {
            Mark(MARK_ABSORB, "DEMO-OK absorb");
        }
        RaiseBroken();
        var now = Sim.Frame();
        if (now % 15 == 0) {
            Regenerate(now);
            if (!staged && now >= 30) {
                Stage();
            }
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
        var begin = 0;
        var end = s.Length;
        while (begin < end && IsSpace((int)s[begin])) {
            begin++;
        }
        while (end > begin && IsSpace((int)s[end - 1])) {
            end--;
        }
        return s.Substring(begin, end - begin);
    }

    /** Whether `a` and `b` are equal ignoring ASCII case. */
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

    public static void Initialize()
    {
        // ------------------------------------------------------------ Registration
        // Top-level code is the module's initialization, where INI names register.
        if (Ini.Registry("Demo.ShieldTypes", LoadShieldType) != Vera20k.Status.Ok) {
            Sim.Log("ini-shield: the name Demo.ShieldTypes is taken");
        }
        if (Ini.Key("Demo.Shield", IniSection.TechnoType, AttachShield) != Vera20k.Status.Ok) {
            Sim.Log("ini-shield: the name Demo.Shield is taken");
        }
        shieldBroken = Ini.Event("Demo.ShieldBroken", EventScope.Object);
        if ((int)shieldBroken == -1) {
            Sim.Log("ini-shield: the name Demo.ShieldBroken is taken");
        }
        // The INI trigger `[DemoShieldRecharge]` calls it (`Action1=Wasm:restoreShield(Subject,40)`).
        Dispatch.NamedAction("restoreShield", RestoreShield);
    }
}
