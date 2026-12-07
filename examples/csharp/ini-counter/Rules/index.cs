using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.IniCounter.Simulation;

internal static class EntryModule
{
    public static int MAX_COUNTERS = 8;

    /** Types in `Count=` and countries in `Houses=`; also a trigger's bindings. */
    public static int MAX_TYPES = 8;

    public static int MAX_HOUSES = 32;

    public static long MAX_STAGE = 20;

    /** Staging waits for a computer house's first building from this frame, takes any of its objects from the second and gives up after the third. */
    public static int STAGE_FROM = 150;

    public static int STAGE_ANY_OBJECT_FROM = 600;

    public static int STAGE_UNTIL = 2400;

    public static List<Counter> counters = [];

    /** `DEMO-OK` lines already written (bits below). */
    public static int marks = 0;

    public static bool stagingDone = false;

    /** Rewards logged so far; the log keeps only its latest lines. */
    public static int rewardLines = 0;

    /** The module events, set in initialization (`NO_ID` when refused). */
    public static int rewardGranted = -1;

    public static int rewardArrived = -1;

    public static int MARK_ENTRY = 1;

    public static int MARK_COUNT = 2;

    public static int MARK_REWARD = 4;

    public static int MARK_EVENT = 8;

    public static int MARK_ARRIVED = 16;

    /** Logs `line` the first time `bit` is marked. */
    public static void Mark(int bit, string line)
    {
        if ((marks & bit) == 0) {
            marks |= bit;
            Sim.Log(line);
        }
    }

    /** Stops the module with a message naming the section and key, as a handler should for a bad value (RFC 0001 section 6h). */
    public static void Stop(string section, string key, string why)
    {
        Sim.Fail("IniCounter: [" + section + "] " + key + ": " + why);
    }

    /** `[section] key`'s value without a comment or surrounding spaces; `""` when missing or empty. */
    public static string Value(string section, string key)
    {
        var text = Rules.Get(section, key);
        var status = Sim.LastStatus;
        if (status == Vera20k.Status.NotFound) {
            return "";
        }
        if (status != Vera20k.Status.Ok) {
            Stop(section, key, "the value cannot be read");
        }
        return Ini.StripComment(text);
    }

    public static long Techno(string section, string key, string name)
    {
        var t = Rules.TechnoType(name);
        if (t == Refs.None) {
            Stop(section, key, "not a TechnoType");
        }
        return t;
    }

    /** An optional TechnoType key; `NO_HANDLE` when missing. */
    public static long OptionalTechno(string section, string key)
    {
        var name = Value(section, key);
        return (name.Length != 0) ? Techno(section, key, name) : Refs.None;
    }

    /** One `Demo.Counters` entry: parse its section, make its `Birth` trigger. */
    public static void LoadCounter(EventRecord record)
    {
        var section = record.EntryName;
        var index = counters.Count;
        if (index == MAX_COUNTERS) {
            Stop("Demo.Counters", section, "more than 8 counters");
        }
        var counter = new Counter();
        var list = Value(section, "Count");
        if (!(list.Length != 0)) {
            Stop(section, "Count", "missing");
        }
        var names = new List<string>(Ini.Split(list));
        for (var i = 0; i < names.Count; i++) {
            if (!(names[i].Length != 0)) {
                continue;
            }
            if (counter.count.Count == MAX_TYPES) {
                Stop(section, "Count", "more than 8 types");
            }
            counter.count.Add(Techno(section, "Count", names[i]));
        }
        if (counter.count.Count == 0) {
            Stop(section, "Count", "no type");
        }
        counter.threshold = Ini.Int(Value(section, "Threshold"), 0);
        if (counter.threshold < 1) {
            Stop(section, "Threshold", "needs a number of 1 or more");
        }
        var reward = Value(section, "Reward");
        if (!(reward.Length != 0)) {
            Stop(section, "Reward", "missing");
        }
        counter.reward = Techno(section, "Reward", reward);
        counter.requires = OptionalTechno(section, "Requires");
        counter.factory = OptionalTechno(section, "Factory");
        var houses = Value(section, "Houses");
        if ((houses.Length != 0)) {
            var countries = new List<string>(Ini.Split(houses));
            for (var i = 0; i < countries.Count; i++) {
                if (!(countries[i].Length != 0)) {
                    continue;
                }
                if (counter.countries.Count == MAX_TYPES) {
                    Stop(section, "Houses", "more than 8 countries");
                }
                var id = Sim.Lookup(NameKind.Country, countries[i]);
                if ((int)id == -1) {
                    Stop(section, "Houses", "not a country");
                }
                counter.countries.Add(Types.Make(NameKind.Country, id));
            }
        }
        var stage = Value(section, "Stage");
        if ((stage.Length != 0)) {
            counter.stage = Ini.Int(stage, -1);
            if (counter.stage < 0 || counter.stage > MAX_STAGE) {
                Stop(section, "Stage", "needs a number from 0 to 20");
            }
        }
        // One trigger for the counter: `Birth` of any counted type, queueing
        // `onCounted` with the counter's index as its parameter text.
        var trigger = Trigger.On(EventKind.Birth);
        for (var i = 0; i < counter.count.Count; i++) {
            trigger.Bind(counter.count[i]);
        }
        if (trigger.EnqueueWith(Dispatch.OnEvent(OnCounted), Target.Subject, index.ToString()).Create() == Refs.None) {
            Stop(section, "Count", "the Birth trigger could not be made");
        }
        counters.Add(counter);
        Sim.Log("IniCounter: counter " + index.ToString() + " [" + section + "]: every " + counter.threshold.ToString() + " births earn a reward");
        Mark(MARK_ENTRY, "DEMO-OK entry");
    }

    // ----------------------------------------------------------------- Houses
    /** `house`'s index, the slot of its tallies; −1 for none. */
    public static int HouseSlot(long house)
    {
        var index = Sim.Get(house, Prop.Index);
        if (Sim.LastStatus != Vera20k.Status.Ok || index < 0 || index >= MAX_HOUSES) {
            return -1;
        }
        return (int)index;
    }

    /** Whether `counter` is for `house`'s country. */
    public static bool Applies(Counter counter, long house)
    {
        if (counter.countries.Count == 0) {
            return true;
        }
        var country = Sim.Get(house, Prop.Country);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return false;
        }
        return counter.countries.Contains(country);
    }

    /** `house`'s first object of type `kind`, or `NO_HANDLE`. */
    public static long Owned(long house, long kind)
    {
        return Query.Objects().OwnedBy(house).OfType(kind).First();
    }

    /** Whether `house` meets `counter`'s `Requires=`. */
    public static bool RequirementMet(Counter counter, long house)
    {
        return counter.requires == Refs.None || Owned(house, counter.requires) != Refs.None;
    }

    public static long FirstBuilding(long house)
    {
        return Query.Objects().OwnedBy(house).Where(Prop.Category, Op.Eq, (long)Category.Building).First();
    }

    /** `object`'s cell, or `NO_HANDLE`. */
    public static long CellOf(long @object)
    {
        if (@object == Refs.None) {
            return Refs.None;
        }
        var cell = Sim.Get(@object, Prop.Cell);
        return Sim.LastStatus == Vera20k.Status.Ok ? cell : Refs.None;
    }

    /** Creates a `kind` for `house` on the first free cell of the rings `from..to` cells around `center`; `NO_HANDLE` for none. */
    public static long PlaceNear(long kind, long house, long center, int from, int to)
    {
        for (var ring = from; ring <= to; ring++) {
            for (var dy = -ring; dy <= ring; dy++) {
                for (var dx = -ring; dx <= ring; dx++) {
                    if (Math.Abs(dx) != ring && Math.Abs(dy) != ring) {
                        continue;
                    }
                    var x = Cell.X(center) + dx;
                    var y = Cell.Y(center) + dy;
                    if (x < 1 || x > 511 || y < 1 || y > 511) {
                        continue;
                    }
                    // An occupied or off-map cell turns the object down; try on.
                    var @object = Actions.CreateObject(Cell.At(x, y), kind, house);
                    if (@object != Refs.None) {
                        return @object;
                    }
                }
            }
        }
        return Refs.None;
    }

    // --------------------------------------------------------------- Counting
    /** A counted type was born: count it for its house while the requirement holds, and grant the reward at the threshold. */
    public static void OnCounted(EventRecord @event)
    {
        var index = (int)Ini.Int(@event.ArgsText, -1);
        if (index < 0 || index >= counters.Count) {
            return;
        }
        // The object may be gone by now (killed in the frame it appeared).
        var house = Vera20k.Techno.Owner(@event.Subject);
        if (house == Refs.None) {
            house = @event.House;
        }
        if (house == Refs.None) {
            return;
        }
        var slot = HouseSlot(house);
        if (slot < 0) {
            return;
        }
        var counter = counters[index];
        if (!Applies(counter, house) || !RequirementMet(counter, house)) {
            return;
        }
        counter.tally[slot] += 1;
        Mark(MARK_COUNT, "DEMO-OK count");
        // A reward with no room stays due: the next birth tries again.
        if (counter.tally[slot] >= counter.threshold && Grant(index, house)) {
            counter.tally[slot] -= counter.threshold;
        }
    }

    /** Creates counter `index`'s reward for `house` and raises the events; `false` when there was no room for it. */
    public static bool Grant(int index, long house)
    {
        var counter = counters[index];
        var factory = counter.factory == Refs.None ? Refs.None : Owned(house, counter.factory);
        // Out through the factory's door; this engine does not take a factory as
        // CreateObject's target yet (`Unsupported`), so a cell beside it.
        var reward = factory == Refs.None ? Refs.None : Actions.CreateObject(factory, counter.reward, house);
        if (reward == Refs.None) {
            var anchor = factory == Refs.None ? FirstBuilding(house) : factory;
            var center = CellOf(anchor);
            if (center != Refs.None) {
                reward = PlaceNear(counter.reward, house, center, 2, 8);
            }
        }
        if (reward == Refs.None) {
            return false;
        }
        Mark(MARK_REWARD, "DEMO-OK reward");
        if (rewardLines < 8) {
            rewardLines++;
            Sim.Log("IniCounter: counter " + index.ToString() + " granted a reward to house " + Sim.Get(house, Prop.Index).ToString());
        }
        if ((int)rewardArrived != -1) {
            Actions.RaiseEvent(rewardArrived, reward, Refs.None, index, 0);
        }
        if ((int)rewardGranted != -1) {
            Actions.RaiseEvent(rewardGranted, Refs.Global, Refs.None, index, 0, house);
        }
        return true;
    }

    /** The code trigger on the global `Demo.RewardGranted`. */
    public static void OnRewardGranted(EventRecord @event)
    {
        if ((marks & MARK_EVENT) == 0) {
            Sim.Log("IniCounter: Demo.RewardGranted heard (counter " + @event.Value.ToString() + ", house " + Sim.Get(@event.House, Prop.Index).ToString() + ")");
        }
        Mark(MARK_EVENT, "DEMO-OK event");
    }

    /** The INI trigger on the object event `Demo.RewardArrived` (`rulesmd.ini`, `[DemoRewardArrived]`). */
    public static void OnRewardArrived(EventRecord @event)
    {
        Mark(MARK_ARRIVED, "IniCounter: an INI trigger heard Demo.RewardArrived on the new unit");
    }

    // ---------------------------------------------------------------- Staging
    public static long[] HOUSES = new long[EntryModule.MAX_HOUSES];

    /** Demo only (`Stage=`): gives each computer house of a counter's `Houses` what the counter needs, then `Stage` counted units. */
    public static void Tick()
    {
        var now = Sim.Frame();
        if (stagingDone || now < STAGE_FROM || now > STAGE_UNTIL) {
            return;
        }
        var page = Query.Houses().Where(Prop.IsHuman, Op.Eq, 0).Where(Prop.IsDefeated, Op.Eq, 0).Page(HOUSES, 0);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        var found = page.Count;
        var pending = false;
        for (var index = 0; index < counters.Count; index++) {
            var counter = counters[index];
            // Without `Houses=` the computer houses include the neutral ones.
            if (counter.stage == 0 || counter.countries.Count == 0) {
                continue;
            }
            for (var i = 0; i < found; i++) {
                long house = HOUSES[i];
                if (!Applies(counter, house)) {
                    continue;
                }
                var slot = HouseSlot(house);
                if (slot < 0 || counter.staged[slot]) {
                    continue;
                }
                if (Stage(counter, house, now)) {
                    counter.staged[slot] = true;
                }
                else {
                    pending = true;
                }
            }
        }
        if (!pending) {
            stagingDone = true;
        }
    }

    /** Stages `counter` for `house`; `false` while the house has nothing to stage beside. */
    public static bool Stage(Counter counter, long house, int now)
    {
        var anchor = FirstBuilding(house);
        if (anchor == Refs.None && now >= STAGE_ANY_OBJECT_FROM) {
            anchor = Query.Objects().OwnedBy(house).First();
        }
        var center = CellOf(anchor);
        if (center == Refs.None) {
            return false;
        }
        List<long> buildings = [counter.requires, counter.factory];
        for (var i = 0; i < buildings.Count; i++) {
            var building = buildings[i];
            if (building != Refs.None && Owned(house, building) == Refs.None && PlaceNear(building, house, center, 4, 14) == Refs.None) {
                Sim.Log("IniCounter: no room to stage a building");
            }
        }
        var made = 0;
        for (long i = 0; i < counter.stage; i++) {
            if (PlaceNear(counter.count[0], house, center, 3, 10) != Refs.None) {
                made++;
            }
        }
        Sim.Log("IniCounter: staged " + made.ToString() + " units for house " + Sim.Get(house, Prop.Index).ToString());
        return true;
    }

    public static void Initialize()
    {
        // ------------------------------------------------------------ Registration
        // Top-level code is the module's initialization, where INI names register.
        if (Ini.Registry("Demo.Counters", LoadCounter) != Vera20k.Status.Ok) {
            Sim.Log("IniCounter: another module already registered Demo.Counters");
        }
        rewardGranted = Ini.Event("Demo.RewardGranted", EventScope.Global);
        if ((int)rewardGranted == -1) {
            Sim.Log("IniCounter: another module already registered Demo.RewardGranted");
        }
        rewardArrived = Ini.Event("Demo.RewardArrived", EventScope.Object);
        if ((int)rewardArrived == -1) {
            Sim.Log("IniCounter: another module already registered Demo.RewardArrived");
        }
        // The INI trigger `[DemoRewardArrived]` calls it (`Action1=Wasm:onRewardArrived`).
        Dispatch.NamedAction("onRewardArrived", OnRewardArrived);
    }
}

internal sealed class Counter
{
    public List<long> count = [];

    public List<long> countries = [];

    public long threshold = 0;

    public long requires = Refs.None;

    public long reward = Refs.None;

    public long factory = Refs.None;

    public long stage = 0;

    public long[] tally = new long[EntryModule.MAX_HOUSES];

    public bool[] staged = new bool[EntryModule.MAX_HOUSES];
}
