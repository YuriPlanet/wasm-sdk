using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.VeteranFury.Simulation.VarsModule;

namespace Examples.VeteranFury.Simulation;

internal static class EntryModule
{
    public static int BOUNTY = 150;

    public static long PROMOTE_AT = 3;

    /** Kills that pay a bounty: the common infantry and tanks of both sides. */
    public static string[] PREY = [UnitNames.GI, UnitNames.Conscript, UnitNames.GuardianGI, UnitNames.FlakTrooper, UnitNames.TeslaTrooper, UnitNames.Initiate, UnitNames.GrizzlyTank, UnitNames.RhinoTank, UnitNames.Ifv, UnitNames.FlakTrack, UnitNames.ApocalypseTank, UnitNames.LasherTank];

    /** Tanks that make a last stand. */
    public static string[] TANKS = [UnitNames.GrizzlyTank, UnitNames.RhinoTank, UnitNames.Ifv, UnitNames.ApocalypseTank, UnitNames.TankDestroyer, UnitNames.LasherTank];

    /** Frames between waves (15 frames a second). */
    public static int WAVE_EVERY = 900;

    /** Construction yards of the three sides. */
    public static string[] YARDS = [BuildingNames.AlliedConstructionYard, BuildingNames.SovietConstructionYard, BuildingNames.YuriConstructionYard];

    /** No cell (`Option<Cell>::None` in the Rust version). */
    public static long NO_CELL = 0;

    public static long[] houses = new long[16];

    public static long[] tanks = new long[6];

    // ----------------------------------------------------- Bounty and veterans
    public static void OnKill(EventRecord e)
    {
        var killer = e.Other;
        var house = Techno.Owner(killer);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        var isHuman = Sim.Get(house, Prop.IsHuman);
        if (Sim.LastStatus != Vera20k.Status.Ok || isHuman != 1) {
            return;
        }
        Actions.AddMoney(house, BOUNTY);
        var kills = Kills.Get(killer) + 1;
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        if (Kills.Set(killer, kills) != Vera20k.Status.Ok) {
            return;
        }
        if (kills == PROMOTE_AT) {
            Modifier.Multiply(killer, Prop.FirepowerMultiplier, Refs.Fixed(1.5), -1);
            Modifier.Multiply(killer, Prop.ArmorMultiplier, Refs.Fixed(1.25), -1);
            var strength = Sim.Get(killer, Prop.Strength);
            if (Sim.LastStatus == Vera20k.Status.Ok) {
                Actions.Heal(killer, (int)strength);
            }
            Sim.Log("Veteran's Fury: a unit made its 3rd kill and became a veteran!");
        }
        else {
            Sim.Log("Veteran's Fury: +150 bounty (that unit's kills: " + kills.ToString() + ")");
        }
    }

    // -------------------------------------------------------------- Last stand
    public static void OnLastStand(EventRecord e)
    {
        var tank = e.Subject;
        // Gone when the hit killed it; 1 once it has made its stand.
        var rallied = Rallied.Get(tank);
        if (Sim.LastStatus != Vera20k.Status.Ok || rallied != 0 || Rallied.Set(tank, 1) != Vera20k.Status.Ok) {
            return;
        }
        // Armor x3 rather than `Unkillable`, which needs a Phobos build.
        Modifier.Multiply(tank, Prop.ArmorMultiplier, Refs.Fixed(3.0), 90);
        Modifier.Multiply(tank, Prop.SpeedMultiplier, Refs.Fixed(1.5), 150);
        Sim.Log("Veteran's Fury: last stand! A tank is armor x3 for 6 s, 50% faster for 10 s.");
    }

    // ------------------------------------------------------------------ Start
    /** Binds `trigger` to each of `names` the rules know. */
    public static void BindTypes(long trigger, string[] names)
    {
        for (var i = 0; i < names.Length; i++) {
            var ty = Rules.TechnoType(names[i]);
            if (ty != Refs.None) {
                TriggerRef.Bind(trigger, ty);
            }
        }
    }

    // ------------------------------------------------------------------- Waves
    public static long CellOf(long @object)
    {
        if (@object == Refs.None) {
            return NO_CELL;
        }
        long cell = Sim.Get(@object, Prop.Cell);
        return Sim.LastStatus == Vera20k.Status.Ok ? cell : NO_CELL;
    }

    /** The cell of `house`'s first construction yard. */
    public static long YardCell(long house)
    {
        for (var i = 0; i < YARDS.Length; i++) {
            var ty = Rules.TechnoType(YARDS[i]);
            if (ty == Refs.None) {
                continue;
            }
            var cell = CellOf(Query.Objects().OwnedBy(house).OfType(ty).First());
            if (cell != NO_CELL) {
                return cell;
            }
        }
        return NO_CELL;
    }

    /** The cell of the first human player's construction yard, or else of their first building. */
    public static long HumanBase()
    {
        var human = Query.Houses().Where(Prop.IsHuman, Op.Eq, 1).First();
        if (human == Refs.None) {
            return NO_CELL;
        }
        var yard = YardCell(human);
        if (yard != NO_CELL) {
            return yard;
        }
        return CellOf(Query.Objects().OwnedBy(human).Where(Prop.Category, Op.Eq, (long)Category.Building).First());
    }

    public static string StatusName(Status status)
    {
        switch (status)
        {
            case Vera20k.Status.Ok:
                return "Ok";
            case Vera20k.Status.Gone:
                return "Gone";
            case Vera20k.Status.NotFound:
                return "NotFound";
            case Vera20k.Status.Refused:
                return "Refused";
            default:
                return "Unsupported";
        }
    }

    public static int Clamp(int value, int lo, int hi)
    {
        return value < lo ? lo : value > hi ? hi : value;
    }

    /**
     * Creates up to `size` tanks of `kind` around `base` for `house` and
     * orders them to attack-move to `target`; returns how many it made.
     */
    public static int SendWave(long house, long @base, long kind, int size, long target)
    {
        var refused = Vera20k.Status.Ok;
        var tried = false;
        var made = 0;
        // A ring of cells around the base; occupied ones refuse the object.
        for (var dy = -4; dy <= 4; dy++) {
            for (var dx = -4; dx <= 4; dx++) {
                if (made == size) {
                    break;
                }
                if (Math.Abs(dx) < 3 && Math.Abs(dy) < 3) {
                    continue;
                }
                var x = Clamp(Cell.X(@base) + dx, 1, 500);
                var y = Clamp(Cell.Y(@base) + dy, 1, 500);
                var tank = Actions.CreateObject(Cell.At(x, y), kind, house);
                if (tank != Refs.None) {
                    tanks[made++] = tank;
                }
                else {
                    refused = Sim.LastStatus;
                    tried = true;
                }
            }
        }
        if (made == 0) {
            Sim.Log("Veteran's Fury: no tank could be placed near (" + Cell.X(@base).ToString() + "," + Cell.Y(@base).ToString() + "): " + (tried ? StatusName(refused) : "no cell tried"));
        }
        else {
            var sent = new long[made];
            for (var i = 0; i < made; i++) {
                sent[i] = tanks[i];
            }
            var status = House.Order(house, Vera20k.Order.AttackMove(sent, target));
            if (status != Vera20k.Status.Ok) {
                Sim.Log("Veteran's Fury: attack order refused: " + StatusName(status));
            }
        }
        return made;
    }

    public static void Waves()
    {
        if (Sim.Frame() < WAVE_EVERY) {
            return;
        }
        var wave = Wave.Get();
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            wave = 0;
        }
        wave += 1;
        Wave.Set(wave);
        var target = HumanBase();
        if (target == NO_CELL) {
            Sim.Log("Veteran's Fury: wave skipped - no human building found");
            return;
        }
        var size = (int)Math.Min(1 + wave, 6);
        var kind = Rules.TechnoType(wave % 2 == 1 ? UnitNames.GrizzlyTank : UnitNames.RhinoTank);
        if (kind == Refs.None) {
            Sim.Log("Veteran's Fury: wave skipped - tank type not found");
            return;
        }
        var page = Query.Houses().Where(Prop.IsHuman, Op.Eq, 0).Where(Prop.IsDefeated, Op.Eq, 0).Page(houses, 0);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            Sim.Log("Veteran's Fury: wave skipped - house search failed");
            return;
        }
        var count = page.Count;
        // Computer opponents are the computer houses with a construction yard;
        // that leaves out the neutral and civilian houses (the engine does not
        // answer `IsCivilian` yet).
        var opponents = 0;
        var sent = 0;
        for (var i = 0; i < count; i++) {
            long house = houses[i];
            var @base = YardCell(house);
            if (@base != NO_CELL) {
                opponents++;
                sent += SendWave(house, @base, kind, size, target);
            }
        }
        if (opponents == 0) {
            Sim.Log("Veteran's Fury: wave skipped - no computer opponent has a construction yard yet");
        }
        if (sent > 0) {
            Sim.Log("Veteran's Fury: wave " + wave.ToString() + " - " + sent.ToString() + " enemy tanks are heading for your base!");
        }
    }

    // ---------------------------------------------------------------- Interest
    public static void Interest()
    {
        if (Sim.Frame() == 0) {
            return;
        }
        var page = Query.Houses().Where(Prop.IsHuman, Op.Eq, 1).Page(houses, 0);
        if (Sim.LastStatus != Vera20k.Status.Ok) {
            return;
        }
        var count = page.Count;
        for (var i = 0; i < count; i++) {
            long house = houses[i];
            var money = Sim.Get(house, Prop.Money);
            if (Sim.LastStatus != Vera20k.Status.Ok) {
                continue;
            }
            var paid = Math.Min(money / 20, 500);
            if (paid > 0 && Actions.AddMoney(house, (int)paid) == Vera20k.Status.Ok) {
                Sim.Log("Veteran's Fury: interest +" + paid.ToString());
            }
        }
    }

    public static void Initialize()
    {
        Dispatch.NamedAction("OnKill", OnKill);
        Dispatch.NamedAction("OnLastStand", OnLastStand);
    }
}
