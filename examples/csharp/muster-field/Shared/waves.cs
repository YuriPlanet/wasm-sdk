using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.MusterField.Shared;

internal static class SharedWavesModule
{
    // The raiders of each wave. (Owner: battle)
    public static int WAVES = 8;

    public static Squad Squad(string id, int count)
    {
        return new Squad(id, count);
    }

    // No mind control, parasites, spawners, aircraft, chained blasts or disguises:
    // a battle must be readable and must end. Each wave holds 1 to 24 raiders
    // (`MAX_RAIDERS`).
    public static Wave[] LIST =
    [
        new Wave("探路散兵", "少量步兵", [Squad(UnitNames.Conscript, 7), Squad(UnitNames.Initiate, 1)], 26),
        new Wave("人潮", "步兵成群，一辆轻坦压阵", [Squad(UnitNames.LasherTank, 1), Squad(UnitNames.Conscript, 7), Squad(UnitNames.GI, 1)], 33),
        new Wave("铁皮先锋", "轻坦开路，备反装甲", [Squad(UnitNames.LasherTank, 5), Squad(UnitNames.GI, 3), Squad(UnitNames.Conscript, 5)], 32),
        new Wave("混成纵队", "步车混编，火力密集", [Squad(UnitNames.GrizzlyTank, 3), Squad(UnitNames.FlakTrack, 3), Squad(UnitNames.Initiate, 5), Squad(UnitNames.FlakTrooper, 3)], 34),
        new Wave("远火阵地", "光棱与狙击，尽快贴近", [Squad(UnitNames.Conscript, 7), Squad(UnitNames.TeslaTrooper, 5), Squad(UnitNames.PrismTank, 3), Squad(UnitNames.Sniper, 4)], 30),
        new Wave("电锋突击", "磁暴与狂兽人贴身", [Squad(UnitNames.TeslaTank, 4), Squad(UnitNames.Brute, 8), Squad(UnitNames.TeslaTrooper, 7)], 35),
        new Wave("钢铁洪流", "重坦成列，反装甲为先", [Squad(UnitNames.RhinoTank, 12), Squad(UnitNames.TankDestroyer, 2), Squad(UnitNames.TeslaTrooper, 4), Squad(UnitNames.Initiate, 4), Squad(UnitNames.FlakTrooper, 2)], 33),
        new Wave("最后总攻", "天启领军，步车齐上", [Squad(UnitNames.ApocalypseTank, 2), Squad(UnitNames.RhinoTank, 6), Squad(UnitNames.TeslaTank, 2), Squad(UnitNames.TeslaTrooper, 5), Squad(UnitNames.PrismTank, 2), Squad(UnitNames.Sniper, 2), Squad(UnitNames.Conscript, 2)], 52),
    ];

    /** Wave `number`, counted from 1. */
    public static Wave Get(long number)
    {
        var at = number - 1 < 0 ? 0 : number - 1 > (long)(WAVES - 1) ? (long)(WAVES - 1) : number - 1;
        return LIST[(int)at];
    }

    public static void Initialize()
    {
    }
}

internal sealed class Squad
{
    public string id;

    public int count;

    public Squad(string id, int count)
    {
        this.id = id;
        this.count = count;
    }
}

internal sealed class Wave
{
    public string name;

    public string hint;

    public Squad[] squads;

    public int bounty;

    public Wave(string name, string hint, Squad[] squads, int bounty)
    {
        this.name = name;
        this.hint = hint;
        this.squads = squads;
        this.bounty = bounty;
    }

    public int Size()
    {
        var size = 0;
        for (var at = 0; at < this.squads.Length; at++) {
            size += this.squads[at].count;
        }
        return size;
    }
}
