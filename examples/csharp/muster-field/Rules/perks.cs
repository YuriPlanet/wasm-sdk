using System;
using System.Collections.Generic;
using Vera20k;
using ContentApi = Examples.MusterField.Shared.SharedContentModule;
using TableApi = Examples.MusterField.Shared.SharedPerksModule;
using static Examples.MusterField.Shared.SharedDataIndexModule;
using StateApi = Examples.MusterField.Simulation.StateModule;
using WorldApi = Examples.MusterField.Simulation.WorldModule;

using Examples.MusterField.Shared;

namespace Examples.MusterField.Simulation;

internal static class PerksModule
{
    public static int PERKS = TableApi.PERKS;

    public static long SECOND = 15;

    /** How long the horn holds: the approach and the first exchange. */
    public static int HORN_FRAMES = 20 * (int)SECOND;

    public static long HEAL_EVERY = 3 * SECOND;

    public static long SHELL_EVERY = 6 * SECOND;

    // One modifier group per effect and property: a group holds one modifier
    // on an object, whatever its property.
    public static int GROUP_CHAMPION_FIRE = 4101;

    public static int GROUP_CHAMPION_ARMOR = 4102;

    public static int GROUP_PLATES = 4103;

    public static int GROUP_BARRELS = 4104;

    public static int GROUP_HORN = 4105;

    public static int GROUP_GRUDGE_FIRE = 4106;

    public static int GROUP_LAST_FIRE = 4107;

    public static int GROUP_LAST_ARMOR = 4108;

    public static long[] TAKEN = new long[TableApi.PERKS];

    // This battle: its first frame, who was fielded, how many of them fell and
    // whether the last of them made the stand.
    public static long started = 0;

    public static long fieldedCount = 0;

    public static long fallenCount = 0;

    public static long stood = 0;

    public static long Taken(int perk)
    {
        if (perk < 0 || perk >= TableApi.PERKS) {
            return 0;
        }
        var count = TAKEN[perk];
        var most = TableApi.TABLE[perk].most;
        return count < 0 ? 0 : count > most ? most : count;
    }

    public static string Name(int perk)
    {
        return TableApi.Name(perk);
    }

    /** A few words for the choice line: what taking it now adds. */
    public static string Effect(int perk)
    {
        return TableApi.Effect(perk, Taken(perk));
    }

    /** How often supply `perk` was taken, for the interface. */
    public static long TakenOf(int perk)
    {
        return Taken(perk);
    }

    /** `choices`' draw: up to three different supplies, −1 for none. */
    public static int[] drawn = new int[3];

    public static int[] OPEN = new int[TableApi.PERKS];

    /** Draws up to three different supplies that can still be taken into `drawn`; whether any was. */
    public static bool Choices()
    {
        var count = 0;
        for (var perk = 0; perk < TableApi.PERKS; perk++) {
            if (Taken(perk) < TableApi.TABLE[perk].most) {
                OPEN[count] = perk;
                count++;
            }
        }
        for (var at = 0; at < 3; at++) {
            drawn[at] = -1;
        }
        for (var at = 0; at < 3 && at < count; at++) {
            var pick = Sim.Random(at, count - 1);
            if (pick < 0) {
                pick = 0;
            }
            pick = Math.Min(pick, count - 1);
            pick = Math.Max(pick, at);
            var swap = OPEN[at];
            OPEN[at] = OPEN[pick];
            OPEN[pick] = swap;
            drawn[at] = OPEN[at];
        }
        return count > 0;
    }

    public static void Grant(int perk)
    {
        if (perk < 0 || perk >= TableApi.PERKS) {
            return;
        }
        if (TAKEN[perk] >= TableApi.TABLE[perk].most) {
            return;
        }
        TAKEN[perk] += 1;
    }

    /** The rank member `at`'s fresh unit gets: 0 rookie, 1 veteran, 2 elite. */
    public static long Rank(int at)
    {
        if (StateApi.IsEmpty(at)) {
            return 0;
        }
        var merc = ContentApi.MERCS[StateApi.KindOf(at)];
        if (StateApi.IsChampion(at)) {
            return merc.champion.rank;
        }
        return (long)merc.tier < Taken(TableApi.DRILL) ? 1 : 0;
    }

    /** Member `at`'s unit if it is on the field and alive, else `NO_HANDLE`. */
    public static long Fielded(int at)
    {
        if (StateApi.IsEmpty(at)) {
            return Refs.None;
        }
        var unit = StateApi.UnitOf(at);
        if (unit == Refs.None || !WorldApi.Alive(unit)) {
            return Refs.None;
        }
        return unit;
    }

    public static void Promote(int at, long unit)
    {
        var due = Rank(at);
        var now = Sim.Get(unit, Prop.Rank);
        if (Sim.LastStatus == Vera20k.Status.Ok && now < due) {
            Sim.Set(unit, Prop.Rank, due);
        }
    }

    /** Multiplies `prop` by `percent` until the unit is gone. */
    public static void Scale(long unit, Prop prop, long percent, int group)
    {
        ScaleFor(unit, prop, percent, -1, group);
    }

    public static void ScaleFor(long unit, Prop prop, long percent, int frames, int group)
    {
        if (percent != 100) {
            Modifier.Create(unit, prop, ModifierOp.Multiply, (percent * Refs.FixedOne) / 100, frames, 0, group);
        }
    }

    public static void Spark(long unit, string anim)
    {
        var id = Rules.Anim(anim);
        if (Sim.LastStatus == Vera20k.Status.Ok) {
            Actions.AttachAnim(unit, id);
        }
    }

    /** After the raiders are placed and before anyone is ordered. */
    public static void BattleStarted()
    {
        started = (long)Sim.Frame();
        fallenCount = 0;
        stood = 0;
        long count = 0;
        for (var at = 0; at < MAX_COMPANY; at++) {
            var unit = Fielded(at);
            if (unit == Refs.None) {
                continue;
            }
            count++;
            Outfit(at, unit);
        }
        fieldedCount = count;
        Barrage();
    }

    public static void Outfit(int at, long unit)
    {
        if (StateApi.IsEmpty(at)) {
            return;
        }
        var merc = ContentApi.MERCS[StateApi.KindOf(at)];
        Promote(at, unit);
        if (StateApi.IsChampion(at)) {
            Scale(unit, Prop.FirepowerMultiplier, merc.champion.fire, GROUP_CHAMPION_FIRE);
            Scale(unit, Prop.ArmorMultiplier, merc.champion.armor, GROUP_CHAMPION_ARMOR);
        }
        if ((merc.tags & ContentApi.VEHICLE) != 0) {
            var percent = 100 + 40 * Taken(TableApi.PLATES);
            Scale(unit, Prop.ArmorMultiplier, percent, GROUP_PLATES);
        }
        if ((merc.tags & ContentApi.ASSAULT) != 0) {
            var percent = 100 + 60 * Taken(TableApi.HORN);
            ScaleFor(unit, Prop.ArmorMultiplier, percent, HORN_FRAMES, GROUP_HORN);
        }
        var cells = Taken(TableApi.BARRELS);
        if (cells > 0) {
            Modifier.Create(unit, Prop.WeaponRangeExtra, ModifierOp.Add, Cell.LeptonsPerCell * cells, -1, 0, GROUP_BARRELS);
        }
    }

    public static void Barrage()
    {
        var left = 100 - 15 * Taken(TableApi.BARRAGE);
        if (left == 100) {
            return;
        }
        for (var at = 0; at < MAX_RAIDERS; at++) {
            var unit = StateApi.raiders[at];
            if (unit == Refs.None) {
                continue;
            }
            var full = Sim.Get(unit, Prop.Strength);
            var fullRead = Sim.LastStatus == Vera20k.Status.Ok;
            var now = Sim.Get(unit, Prop.Health);
            if (!fullRead || Sim.LastStatus != Vera20k.Status.Ok) {
                continue;
            }
            var to = Math.Max((full * left) / 100, 1);
            if (to < now && Sim.Set(unit, Prop.Health, to) == Vera20k.Status.Ok) {
                Spark(unit, AnimationNames.SmallExplosion);
            }
        }
    }

    /** Every frame of a battle: work once a second. */
    public static void BattleTick(int now)
    {
        var since = (long)now - started;
        if (since <= 0 || since % SECOND != 0) {
            return;
        }
        var medics = Taken(TableApi.MEDICS);
        var guns = Taken(TableApi.GUNS);
        var watched = Taken(TableApi.GRUDGE) > 0 || (Taken(TableApi.LAST_STAND) > 0 && stood == 0);
        var heals = medics > 0 && since % HEAL_EVERY == 0;
        if (watched || heals) {
            long living = 0;
            long last = Refs.None;
            for (var at = 0; at < MAX_COMPANY; at++) {
                var unit = Fielded(at);
                if (unit == Refs.None) {
                    continue;
                }
                living++;
                last = unit;
                if (heals) {
                    Heal(unit, 4 * medics);
                }
            }
            if (watched) {
                Fell(living, last);
            }
        }
        if (guns > 0 && since % SHELL_EVERY == 0) {
            Shell(guns);
        }
    }

    public static void Heal(long unit, long percent)
    {
        var full = Sim.Get(unit, Prop.Strength);
        var fullRead = Sim.LastStatus == Vera20k.Status.Ok;
        var now = Sim.Get(unit, Prop.Health);
        if (!fullRead || Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        if (now < full) {
            var amount = (full * percent) / 100;
            amount = amount < 1 ? 1 : amount > (long)int.MaxValue ? (long)int.MaxValue : amount;
            Actions.Heal(unit, (int)amount);
        }
    }

    public static void Fell(long living, long last)
    {
        var fallen = Math.Max(fieldedCount - living, 0);
        if (fallen > fallenCount) {
            fallenCount = fallen;
            var percent = 100 + 20 * Taken(TableApi.GRUDGE) * fallen;
            for (var at = 0; at < MAX_COMPANY; at++) {
                var unit = Fielded(at);
                if (unit != Refs.None) {
                    Scale(unit, Prop.FirepowerMultiplier, percent, GROUP_GRUDGE_FIRE);
                }
            }
        }
        // Someone has to have fallen: a company of one makes no stand.
        if (last == Refs.None || living != 1 || fallen <= 0) {
            return;
        }
        var survivor = last;
        if (Taken(TableApi.LAST_STAND) > 0 && stood == 0) {
            stood = 1;
            var full = Sim.Get(survivor, Prop.Strength);
            if (Sim.LastStatus == Vera20k.Status.Ok) {
                Sim.Set(survivor, Prop.Health, full);
            }
            Scale(survivor, Prop.FirepowerMultiplier, 200, GROUP_LAST_FIRE);
            Scale(survivor, Prop.ArmorMultiplier, 200, GROUP_LAST_ARMOR);
            Spark(survivor, AnimationNames.Ring1);
        }
    }

    /** A shell on the raider with the most health, through armor of every kind. */
    public static void Shell(long guns)
    {
        long target = Refs.None;
        long most = 0;
        for (var at = 0; at < MAX_RAIDERS; at++) {
            var unit = StateApi.raiders[at];
            if (unit == Refs.None) {
                continue;
            }
            var hp = Sim.Get(unit, Prop.Health);
            if (Sim.LastStatus != Vera20k.Status.Ok || hp <= 0) {
                continue;
            }
            // Of equals the last, as Rust's `max_by_key` picks.
            if (target == Refs.None || hp >= most) {
                target = unit;
                most = hp;
            }
        }
        var warhead = Rules.Warhead(WarheadNames.Super);
        if (target == Refs.None || warhead == Refs.None) {
            return;
        }
        Spark(target, AnimationNames.Explosion);
        Actions.Damage(target, (int)(100 * guns), warhead);
    }

    /** Extra pay for a finished wave, won or lost. */
    public static int BonusPay(long kills, bool won)
    {
        var held = kills < 0 ? 0 : kills > (long)MAX_RAIDERS ? (long)MAX_RAIDERS : kills;
        return (int)(Taken(TableApi.LEDGER) * (100 + 15 * held));
    }

    public static void Initialize()
    {
    }
}
