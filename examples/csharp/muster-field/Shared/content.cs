using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.MusterField.Shared;

internal static class SharedContentModule
{
    // The mercenaries. (Owner: content)
    //
    // Each was measured in this engine against the others at equal budgets,
    // under both owners; the prices follow those battles. None beats all the
    // others: foot loses to the flak track and the Gattling tank, those to
    // guns, guns to shock troopers and brutes, and those two to commandos.
    /** What a supply can apply to; a mercenary has one or more. */
    public static uint FOOT = 1 << 0;

    public static uint VEHICLE = 1 << 1;

    /** Fights from a distance. */
    public static uint RANGED = 1 << 2;

    /** Closes in: a weapon range of four cells or less. */
    public static uint ASSAULT = 1 << 3;

    public static Champion Elite(long fire, long armor)
    {
        return new Champion(2, fire, armor);
    }

    /** For the types whose elite weapons alone would clear a wave. */
    public static Champion Veteran(long fire, long armor)
    {
        return new Champion(1, fire, armor);
    }

    public static Merc[] MERCS =
    [
        new Merc(UnitNames.Conscript, "动员兵", 130, 0, FOOT | ASSAULT, Elite(110, 125)),
        new Merc(UnitNames.GI, "美国大兵", 135, 0, FOOT | ASSAULT, Elite(105, 120)),
        new Merc(UnitNames.FlakTrooper, "防空步兵", 160, 0, FOOT, Elite(115, 170)),
        new Merc(UnitNames.Initiate, "尤里新兵", 190, 0, FOOT, Elite(110, 135)),
        new Merc(UnitNames.TeslaTrooper, "磁暴步兵", 280, 0, FOOT | ASSAULT, Elite(72, 85)),
        new Merc(UnitNames.Sniper, "狙击手", 340, 1, FOOT | RANGED, Elite(100, 150)),
        new Merc(UnitNames.Brute, "狂兽人", 420, 1, FOOT | ASSAULT, Elite(115, 175)),
        new Merc(UnitNames.FlakTrack, "防空履带车", 480, 1, VEHICLE, Elite(115, 145)),
        new Merc(UnitNames.GattlingTank, "盖特坦克", 590, 1, VEHICLE, Elite(130, 152)),
        new Merc(UnitNames.GrizzlyTank, "灰熊坦克", 620, 1, VEHICLE, Elite(70, 85)),
        new Merc(UnitNames.NavySeal, "海豹突击队", 640, 2, FOOT, Elite(100, 260)),
        new Merc(UnitNames.TankDestroyer, "坦克杀手", 780, 2, VEHICLE, Elite(120, 175)),
        new Merc(UnitNames.PrismTank, "光棱坦克", 900, 2, VEHICLE | RANGED, Veteran(170, 215)),
        new Merc(UnitNames.TeslaTank, "磁能坦克", 1120, 2, VEHICLE | ASSAULT, Veteran(112, 116)),
        new Merc(UnitNames.ApocalypseTank, "天启坦克", 1300, 2, VEHICLE, Veteran(92, 119)),
    ];

    /** Mercenary `kind`, or the first for an index out of the table. */
    public static Merc Merc(int kind)
    {
        return kind >= 0 && kind < MERCS.Length ? MERCS[kind] : MERCS[0];
    }

    public static void Initialize()
    {
    }
}

internal sealed class Champion
{
    public long rank;

    public long fire;

    public long armor;

    public Champion(long rank, long fire, long armor)
    {
        this.rank = rank;
        this.fire = fire;
        this.armor = armor;
    }
}

internal sealed class Merc
{
    public string id;

    public string name;

    public int price;

    public int tier;

    public uint tags;

    public Champion champion;

    public Merc(string id, string name, int price, int tier, uint tags, Champion champion)
    {
        this.id = id;
        this.name = name;
        this.price = price;
        this.tier = tier;
        this.tags = tags;
        this.champion = champion;
    }
}
