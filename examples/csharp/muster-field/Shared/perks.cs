using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.MusterField.Shared;

internal static class SharedPerksModule
{
    // The supplies' names and how often each can be taken. What they do is
    // the simulation's (`perks` in `rules.wasm`). (Owner: content)
    public static int PERKS = 10;

    public static int BARRAGE = 0;

    public static int MEDICS = 1;

    public static int LAST_STAND = 2;

    public static int LEDGER = 3;

    public static int DRILL = 4;

    public static int PLATES = 5;

    public static int BARRELS = 6;

    public static int HORN = 7;

    public static int GRUDGE = 8;

    public static int GUNS = 9;

    public static Perk[] TABLE = [new Perk("开场炮轰", "敌开战损血15%", "敌开战损血15%", 2), new Perk("野战医疗", "每3秒回血4%", "每3秒回血4%", 2), new Perk("背水一战", "独存回满且翻倍", "独存回满且翻倍", 1), new Perk("战利账房", "每场+100杀+15", "每场+100杀+15", 2), new Perk("老兵教头", "低价兵成老兵", "中价兵也成老兵", 2), new Perk("焊接钢板", "载具护甲+40%", "载具护甲+40%", 2), new Perk("加长枪管", "射程+1格", "射程+1格", 2), new Perk("冲锋号角", "短程前20秒护甲+60%", "短程前20秒护甲+60%", 2), new Perk("同袍血债", "每亡一人火力+20%", "每亡一人火力+20%", 2), new Perk("后方炮援", "每6秒轰最强敌", "每6秒轰最强敌", 2)];

    public static string Name(int perk)
    {
        return perk >= 0 && perk < TABLE.Length ? TABLE[perk].name : "";
    }

    /** What taking `perk` adds once it was taken `taken` times. */
    public static string Effect(int perk, long taken)
    {
        if (perk < 0 || perk >= TABLE.Length) {
            return "";
        }
        var entry = TABLE[perk];
        return taken > 0 ? entry.again : entry.first;
    }

    public static void Initialize()
    {
    }
}

internal sealed class Perk
{
    public string name;

    public string first;

    public string again;

    public long most;

    public Perk(string name, string first, string again, long most)
    {
        this.name = name;
        this.first = first;
        this.again = again;
        this.most = most;
    }
}
