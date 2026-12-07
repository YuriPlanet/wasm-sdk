using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.IniAura.Simulation.VarsModule;

namespace Examples.IniAura.Simulation;

internal static class EntryModule
{
    // ------------------------------------------------------------------ State
    public static int MAX_AURAS = 16;

    public static int MAX_EMITTER_TYPES = 64;

    public static int NAME_BYTES = 32;

    // Bound host scans as well as guest work to the per-frame budget.
    private const int EMITTERS_PER_FRAME = 3;

    /** `find` pages of emitters per frame, empty ones included. */
    private const int EMITTER_PAGES_PER_FRAME = 6;

    /** Units one emitter reaches per refresh: pages of `TARGET_PAGE`. */
    public static int TARGET_PAGES = 2;

    public static int TARGET_PAGE = 32;

    /** A modifier lasts its aura's interval plus this, so a refresh spread over a few frames never leaves a gap. */
    public static int SLACK = 30;

    public static long MIN_INTERVAL = 15;

    public static long MAX_INTERVAL = 900;

    public static long MAX_RADIUS = 20;

    /** The `DEMO-OK` marks, one bit each. */
    public static int MARK_ENTRY = 1;

    public static int MARK_KEY = 2;

    public static int MARK_APPLY = 4;

    public static int MARK_EVENT = 8;

    public static int MARK_ACTION = 16;

    public static List<Aura> auras = [];

    /** Emitting types and, bit `i`, whether they emit aura `i`. */
    public static List<long> emitterTypes = [];

    public static List<uint> emitterMasks = [];

    public static int marks = 0;

    /** `Demo.AuraEntered`, set in initialization (`NO_ID` when refused). */
    public static int auraEntered = -1;

    /** `find` buffers: emitter pages of 1 to `EMITTERS_PER_FRAME`, by length, and one target page. */
    public static long[][] EMITTER_BUFS = new long[EMITTERS_PER_FRAME + 1][];

    public static long[] TARGETS = new long[TARGET_PAGE];
    private static readonly Query EmitterQuery = Query.Objects();
    private static readonly Query TargetQuery = Query.Objects();

    public static long[] HOUSES = new long[8];

    /** The properties whose owners read modifiers (status document, "Wired"). */
    public static Prop[] WIRED = [Prop.FirepowerMultiplier, Prop.SpeedMultiplier, Prop.ArmorMultiplier, Prop.ROFMultiplier];

    /** What `stage` places: type, the enemy's (else the player's), cells to the side of the player's first object. */
    public static string[] STAGED_TYPES = [UnitNames.GrizzlyTank, UnitNames.GI, UnitNames.GI, UnitNames.RhinoTank, UnitNames.Conscript, UnitNames.Conscript];

    public static bool[] STAGED_ENEMY = [false, false, false, true, true, true];

    public static int[] STAGED_DX = [3, 3, 3, 6, 6, 6];

    /** Cells tried around a cluster's center, nearest first (x, y pairs). */
    public static int[] OFFSETS = [0, 0, 1, 0, 0, 1, -1, 0, 0, -1, 1, 1, -1, 1, 1, -1, -1, -1, 2, 0, 0, 2, -2, 0, 0, -2, 2, 1, 1, 2, -2, -1, -1, -2, 2, 2, -2, 2, 2, -2, -2, -2];

    /** Whether `mark` is new; records it. */
    public static bool First(int mark)
    {
        var fresh = (marks & mark) == 0;
        marks |= mark;
        return fresh;
    }

    // ------------------------------------------------------- INI: aura types
    /** One `[Demo.AuraTypes]` entry: reads and checks its section. */
    public static void LoadAura(EventRecord record)
    {
        var section = record.EntryName;
        if (System.Text.Encoding.UTF8.GetByteCount(section) > NAME_BYTES) {
            Stop(Bad(section, "", "the section name is over 32 characters"));
        }
        if (auras.Count == MAX_AURAS) {
            Stop(Bad(section, "", "more than 16 aura types"));
        }
        var text = Rules.Get(section, "Radius");
        var found = Sim.LastStatus == Vera20k.Status.Ok;
        var radius = Ini.Int(text, 0);
        if (!found || Sim.LastStatus != Vera20k.Status.Ok || radius < 1 || radius > MAX_RADIUS) {
            Stop(Bad(section, "Radius", "needs a whole number of cells, 1 to 20"));
        }
        text = Rules.Get(section, "Property");
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            Stop(Bad(section, "Property", "is missing"));
        }
        var prop = (Prop)Sim.Lookup(NameKind.Property, Trim(text));
        if ((int)prop == -1 || Array.IndexOf(WIRED, prop) < 0) {
            Stop(Bad(section, "Property", "needs FirepowerMultiplier, SpeedMultiplier, ArmorMultiplier or ROFMultiplier"));
        }
        var op = ModifierOp.Multiply;
        text = Rules.Get(section, "Op");
        if (Sim.LastStatus == Vera20k.Status.Ok) {
            text = Trim(text);
            if (!(text.Length != 0) || SameAscii(text, "multiply")) {
                op = ModifierOp.Multiply;
            }
            else {
                if (SameAscii(text, "add")) {
                    op = ModifierOp.Add;
                }
                else {
                    if (SameAscii(text, "override")) {
                        op = ModifierOp.Override;
                    }
                    else {
                        Stop(Bad(section, "Op", "needs add, multiply or override"));
                    }
                }
            }
        }
        text = Rules.Get(section, "Value");
        found = Sim.LastStatus == Vera20k.Status.Ok;
        var value = ParseFixed(text);
        if (!found || !parsed) {
            Stop(Bad(section, "Value", "needs a decimal number such as 1.25"));
        }
        var enemies = false;
        text = Rules.Get(section, "Affects");
        if (Sim.LastStatus == Vera20k.Status.Ok) {
            text = Trim(text);
            if (!(text.Length != 0) || SameAscii(text, "allies")) {
                enemies = false;
            }
            else {
                if (SameAscii(text, "enemies")) {
                    enemies = true;
                }
                else {
                    Stop(Bad(section, "Affects", "needs allies or enemies"));
                }
            }
        }
        long interval = 30;
        text = Rules.Get(section, "Interval");
        if (Sim.LastStatus == Vera20k.Status.Ok) {
            interval = Ini.Int(text, 0);
            if (Sim.LastStatus != Vera20k.Status.Ok || interval < MIN_INTERVAL || interval > MAX_INTERVAL) {
                Stop(Bad(section, "Interval", "needs 15 to 900 frames"));
            }
        }
        var aura = new Aura();
        aura.name = section;
        aura.prop = prop;
        aura.op = op;
        aura.value = value;
        aura.radius = (int)(radius * Cell.LeptonsPerCell);
        aura.enemies = enemies;
        aura.interval = (int)interval;
        auras.Add(aura);
        if (First(MARK_ENTRY)) {
            Sim.Log("DEMO-OK entry " + section + " radius " + radius.ToString() + " interval " + interval.ToString());
        }
    }

    /** Whether the latest `parseFixed` read a number. */
    public static bool parsed = false;

    /** A decimal such as `1.25` or `-0.5` as a `fixed` value (16 fraction bits), rounded; integer arithmetic only. Sets `parsed`. */
    public static long ParseFixed(string input)
    {
        parsed = false;
        var text = Trim(input);
        if (!(text.Length != 0)) {
            return 0;
        }
        var at = 0;
        var negative = false;
        var c = (int)text[0];
        if (c == 45 || c == 43) {
            negative = c == 45;
            at = 1;
        }
        var rest = text.Substring(at);
        var dot = rest.IndexOf(".", StringComparison.Ordinal);
        var whole = dot < 0 ? rest : rest.Substring(0, dot - 0);
        var fraction = dot < 0 ? "" : rest.Substring(dot + 1);
        if (!(whole.Length != 0) && !(fraction.Length != 0)) {
            return 0;
        }
        long @int = 0;
        for (var i = 0; i < whole.Length; i++) {
            var digit = (int)whole[i] - 48;
            if (digit < 0 || digit > 9) {
                return 0;
            }
            @int = @int * 10 + (long)digit;
            if (@int > 32767) {
                return 0;
            }
        }
        long num = 0;
        long den = 1;
        for (var i = 0; i < fraction.Length; i++) {
            var digit = (int)fraction[i] - 48;
            if (digit < 0 || digit > 9) {
                return 0;
            }
            // Six digits are finer than 1/65536; the rest are checked only.
            if (den < 1000000) {
                num = num * 10 + (long)digit;
                den *= 10;
            }
        }
        var value = @int * Refs.FixedOne + (num * Refs.FixedOne + den / 2) / den;
        parsed = true;
        return negative ? -value : value;
    }

    // ------------------------------------------------------ INI: Demo.Aura=
    /** One TechnoType with `Demo.Aura=`: the auras it emits. */
    public static void LoadEmitter(EventRecord record)
    {
        var value = record.IniValue;
        uint mask = 0;
        var parts = new List<string>(Ini.Split(value));
        for (var p = 0; p < parts.Count; p++) {
            var part = parts[p];
            if (!(part.Length != 0)) {
                continue;
            }
            var index = -1;
            for (var i = 0; i < auras.Count; i++) {
                if (SameAscii(auras[i].name, part)) {
                    index = i;
                    break;
                }
            }
            if (index < 0) {
                Stop("ini-aura: [" + SectionOf(record) + "] Demo.Aura: " + part + " is not listed in [Demo.AuraTypes]");
            }
            mask |= ((uint)1) << index;
        }
        if (mask == 0) {
            return;
        }
        if (emitterTypes.Count == MAX_EMITTER_TYPES) {
            Stop(Bad(SectionOf(record), "Demo.Aura", "more than 64 types emit auras"));
        }
        emitterTypes.Add(record.Subject);
        emitterMasks.Add(mask);
        if (First(MARK_KEY)) {
            Sim.Log("DEMO-OK key " + SectionOf(record) + " emits " + value);
        }
    }

    public static string SectionOf(EventRecord record)
    {
        var name = record.SectionName;
        return (name.Length != 0) ? name : "?";
    }

    // ------------------------------------------------------------------ Start
    public static void Start()
    {
        var now = Sim.Frame();
        // Staggered, so the auras do not all refresh on one frame.
        for (var i = 0; i < auras.Count; i++) {
            auras[i].nextDue = now + 1 + 7 * i;
        }
        Sim.Log("ini-aura: " + auras.Count.ToString() + " aura types, " + emitterTypes.Count.ToString() + " emitting types");
        Stage();
    }

    /** Places a few emitters and units of the human player and its enemy close enough for both auras to reach across. */
    public static void Stage()
    {
        long human = Query.Houses().Where(Prop.IsHuman, Op.Eq, 1).First();
        if (human == Refs.None) {
            Sim.Log("ini-aura: no human player, nothing staged");
            return;
        }
        var enemy = EnemyOf(human);
        var anchor = Query.Objects().OwnedBy(human).First();
        var at = Sim.Get(anchor, Prop.Cell);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            Sim.Log("ini-aura: the player has no object, nothing staged");
            return;
        }
        var x = Cell.X(at);
        var y = Cell.Y(at);
        var placed = 0;
        for (var i = 0; i < STAGED_TYPES.Length; i++) {
            var house = STAGED_ENEMY[i] ? enemy : human;
            if (house == Refs.None) {
                continue;
            }
            var t = Rules.TechnoType(STAGED_TYPES[i]);
            if (t == Refs.None) {
                continue;
            }
            var dx = STAGED_DX[i];
            // To the right of the anchor, else to its left.
            if (Place(t, house, x + dx, y + 1) || Place(t, house, x - dx, y + 1)) {
                placed++;
            }
        }
        Sim.Log("ini-aura: staged " + placed.ToString() + " units beside the player");
    }

    /** The first undefeated enemy house of `human` that owns an object. */
    public static long EnemyOf(long human)
    {
        var find = Query.Houses().SeenBy(human).Where(Prop.Relation, Op.Eq, (long)Relation.Enemy).Where(Prop.IsDefeated, Op.Eq, 0);
        long after = 0;
        for (var n = 0; n < 8; n++) {
            var page = find.Page(HOUSES, after);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                break;
            }
            var count = page.Count;
            var next = page.Next;
            for (var i = 0; i < count; i++) {
                long house = HOUSES[i];
                if (Query.Objects().OwnedBy(house).First() != Refs.None) {
                    return house;
                }
            }
            if (next == 0) {
                break;
            }
            after = next;
        }
        return Refs.None;
    }

    /** Creates `t` for `house` on the first free cell around (`cx`, `cy`). */
    public static bool Place(long t, long house, int cx, int cy)
    {
        for (var i = 0; i < OFFSETS.Length; i += 2) {
            var x = cx + OFFSETS[i];
            var y = cy + OFFSETS[i + 1];
            if (x < 0 || x > 65535 || y < 0 || y > 65535) {
                continue;
            }
            if (Actions.CreateObject(Cell.At(x, y), t, house) != Refs.None) {
                return true;
            }
        }
        return false;
    }

    // ------------------------------------------------------------------ Frame
    public static void Tick()
    {
        var now = Sim.Frame();
        var count = auras.Count;
        if (count == 0 || emitterTypes.Count == 0) {
            return;
        }
        var emittersLeft = EMITTERS_PER_FRAME;
        var pagesLeft = EMITTER_PAGES_PER_FRAME;
        var begin = now % count;
        for (var k = 0; k < count; k++) {
            var i = (begin + k) % count;
            var aura = auras[i];
            if (!aura.active && now >= aura.nextDue) {
                aura.active = true;
                aura.typeCursor = 0;
                aura.after = 0;
                aura.nextDue = now + aura.interval;
            }
            while (aura.active && emittersLeft > 0 && pagesLeft > 0) {
                pagesLeft--;
                emittersLeft -= RefreshPage(i, emittersLeft);
            }
        }
    }

    /** One page of aura `i`'s emitters, at most `room`; returns how many. */
    public static int RefreshPage(int i, int room)
    {
        var aura = auras[i];
        uint bit = ((uint)1) << i;
        var cursor = aura.typeCursor;
        while (cursor < emitterTypes.Count && (emitterMasks[cursor] & bit) == 0) {
            cursor++;
        }
        if (cursor >= emitterTypes.Count) {
            aura.active = false;
            return 0;
        }
        var buf = EMITTER_BUFS[Math.Min(room, EMITTERS_PER_FRAME)];
        var page = EmitterQuery.OfType(emitterTypes[cursor]).Page(buf, aura.after);
        var count = 0;
        long next = 0;
        if (Sim.LastStatus == Vera20k.Status.Ok) {
            count = page.Count;
            next = page.Next;
        }
        if (next == 0) {
            aura.typeCursor = cursor + 1;
            aura.after = 0;
        }
        else {
            aura.typeCursor = cursor;
            aura.after = next;
        }
        for (var e = 0; e < count; e++) {
            Cover(i, aura, buf[e]);
        }
        return count;
    }

    /** Gives every unit aura `i` of `emitter` reaches its modifier. */
    public static void Cover(int i, Aura aura, long emitter)
    {
        var owner = Techno.Owner(emitter);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        var at = Sim.Get(emitter, Prop.Cell);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        // Self (0) and allies (1), or enemies (2); never neutral houses.
        var op = aura.enemies ? Op.Eq : Op.Le;
        var relation = aura.enemies ? Relation.Enemy : Relation.Ally;
        var find = TargetQuery.ClearFilters().Near(at, aura.radius).SeenBy(owner).Where(Prop.Category, Op.Le, (long)Category.Vehicle).Where(Prop.Relation, op, (long)relation);
        long after = 0;
        for (var n = 0; n < TARGET_PAGES; n++) {
            var page = find.Page(TARGETS, after);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                return;
            }
            // The page is shared and `touch` makes calls: keep its values first.
            var count = page.Count;
            var next = page.Next;
            for (var u = 0; u < count; u++) {
                Touch(i, aura, emitter, TARGETS[u]);
            }
            if (next == 0) {
                return;
            }
            after = next;
        }
    }

    /** Applies aura `i` to `unit`; on the first cover, raises `Demo.AuraEntered` on it. */
    public static void Touch(int i, Aura aura, long emitter, long unit)
    {
        // The group is the aura's: re-applying replaces, it never stacks.
        Modifier.Create(unit, aura.prop, aura.op, aura.value, aura.interval + SLACK, emitter, i + 1);
        if (Sim.LastStatus == Vera20k.Status.Ok && First(MARK_APPLY)) {
            Sim.Log("DEMO-OK apply " + aura.name);
        }
        // Registration failed in initialization (logged there): an unknown event
        // ID would stop the module.
        if ((int)auraEntered == -1) {
            return;
        }
        long bit = ((long)1) << i;
        var seen = AuraSeen.Get(unit);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        if ((seen & bit) != 0 || AuraSeen.Set(unit, seen | bit) != Vera20k.Status.Ok) {
            return;
        }
        var raised = Actions.RaiseEvent(auraEntered, unit, emitter, (long)i, 0);
        if (raised == Vera20k.Status.Ok && First(MARK_EVENT)) {
            Sim.Log("DEMO-OK event Demo.AuraEntered for " + aura.name);
        }
    }

    // ----------------------------------------------------------------- Action
    /** `Wasm:auraHello(target,text)`: logs the parameter text the first time. */
    public static void AuraHello(EventRecord record)
    {
        var words = record.ArgsText;
        if (words.Length != 0 && First(MARK_ACTION)) {
            Sim.Log("DEMO-OK action auraHello(" + words + ")");
        }
    }

    // ---------------------------------------------------------------- Helpers
    /** A message naming `[section] key` for a bad value. */
    public static string Bad(string section, string key, string why)
    {
        return "ini-aura: [" + section + "] " + ((key.Length != 0) ? key + " " : "") + why;
    }

    /** Logs `line` and stops the module: a wrong INI value stops it, as RFC 0001 section 6h asks. */
    public static void Stop(string line)
    {
        Sim.Fail(line);
    }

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
        for (var i = 0; i <= EMITTERS_PER_FRAME; i++) {
            EMITTER_BUFS[i] = new long[i];
        }
        // ------------------------------------------------------------ Registration
        // Top-level code is the module's initialization, where INI names register.
        if (Ini.Registry("Demo.AuraTypes", LoadAura) != Vera20k.Status.Ok) {
            Sim.Log("ini-aura: Demo.AuraTypes is already taken");
        }
        if (Ini.Key("Demo.Aura", IniSection.TechnoType, LoadEmitter) != Vera20k.Status.Ok) {
            Sim.Log("ini-aura: Demo.Aura is already taken");
        }
        auraEntered = Ini.Event("Demo.AuraEntered", EventScope.Object);
        if ((int)auraEntered == -1) {
            Sim.Log("ini-aura: Demo.AuraEntered is already taken");
        }
        // The INI trigger `[AuraHello]` calls it (`Action2=Wasm:auraHello(Subject,welcome)`).
        Dispatch.NamedAction("auraHello", AuraHello);
    }
}

internal sealed class Aura
{
    public string name = "";

    public Prop prop = 0;

    public ModifierOp op = ModifierOp.Multiply;

    public long value = 0;

    public int radius = 0;

    public bool enemies = false;

    public int interval = 0;

    public int nextDue = 0;

    public bool active = false;

    public int typeCursor = 0;

    public long after = 0;
}
