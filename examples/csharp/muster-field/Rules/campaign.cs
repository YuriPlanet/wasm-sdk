using System;
using System.Collections.Generic;
using Vera20k;
using WavesApi = Examples.MusterField.Shared.SharedWavesModule;
using static Examples.MusterField.Shared.SharedProtoModule;
using BattleApi = Examples.MusterField.Simulation.BattleModule;
using PerksApi = Examples.MusterField.Simulation.PerksModule;
using StateApi = Examples.MusterField.Simulation.StateModule;
using static Examples.MusterField.Simulation.TextModule;
using WorldApi = Examples.MusterField.Simulation.WorldModule;

using Examples.MusterField.Shared;

namespace Examples.MusterField.Simulation;

internal static class CampaignModule
{
    public static long PURSE = 1600;

    public static long START_BANNERS = 3;

    public static long WAGE = 420;

    /** Added to the wage per wave. */
    public static long WAGE_STEP = 115;

    public static long NOTHING = 0;

    public static long WON = 1;

    public static long LOST = 2;

    /** What `settle` leaves for the next muster's one line. */
    public static long result = NOTHING;

    public static long kills = 0;

    public static long paid = 0;

    public static long supply = 0;

    /** The last battle as `packLast` packs it; unlike `result` it stays. */
    public static long lastPacked = 0;

    public static int NEXT_MUSTER = 0;

    public static int NEXT_VICTORY = 1;

    public static int NEXT_DEFEAT = 2;

    public static long Clamp(long value, long lo, long hi)
    {
        return value < lo ? lo : value > hi ? hi : value;
    }

    /** The purse and the banners of a new campaign. */
    public static void Begin()
    {
        StateApi.SetWave(1);
        StateApi.SetBanners(START_BANNERS);
        StateApi.SetPicks(0);
        result = NOTHING;
        lastPacked = 0;
        var change = Clamp(PURSE - WorldApi.Credits(), (long)int.MinValue, (long)int.MaxValue);
        WorldApi.Pay((int)change);
    }

    /**
     * Pays for the battle, win or lose. It prints only when the campaign is
     * over: otherwise the muster follows in the same frame, whose one campaign
     * line is `announce`'s.
     */
    public static int Settle(bool won, long reportKills)
    {
        var number = Clamp(StateApi.wave, 1, (long)WavesApi.WAVES);
        var wave = WavesApi.Get(number);
        var killed = Clamp(reportKills, 0, (long)wave.Size());
        var wage = WAGE + WAGE_STEP * number;
        var bounty = killed * (long)wave.bounty;
        var bonus = (long)PerksApi.BonusPay(killed, won);
        var due = Clamp(wage + bounty + bonus, 0, (long)int.MaxValue);
        var got = WorldApi.Pay((int)due) ? due : 0;
        result = won ? WON : LOST;
        kills = killed;
        paid = got;
        supply = 0;
        var next = NEXT_MUSTER;
        if (!won) {
            var left = Math.Max(StateApi.banners - 1, 0);
            StateApi.SetBanners(left);
            next = left == 0 ? NEXT_DEFEAT : NEXT_MUSTER;
        }
        else {
            if (number >= (long)WavesApi.WAVES) {
                next = NEXT_VICTORY;
            }
            else {
                StateApi.SetWave(number + 1);
                if (number == 2 || number == 4 || number == 6) {
                    StateApi.SetPicks(StateApi.picks + 1);
                    supply = 1;
                }
            }
        }
        lastPacked = PackLast(won ? 1 : 2, supply == 1, killed, got);
        if (next != NEXT_MUSTER) {
            Say(Outcome(new Line()));
            result = NOTHING;
        }
        return next;
    }

    /** The last battle in a few words, if there was one. */
    public static Line Outcome(Line line)
    {
        string word;
        if (result == WON) {
            word = "胜，歼";
        }
        else {
            if (result == LOST) {
                word = "败，歼";
            }
            else {
                return line;
            }
        }
        line.Text(word).Num(kills).Text("，得").Num(paid);
        return supply == 1 ? line.Text("＋补给。") : line.Text("。");
    }

    /**
     * The one campaign line of a muster: how the last battle went, then the
     * wave, where it comes from, what it is and the banners.
     */
    public static void Announce()
    {
        var number = StateApi.wave;
        var wave = WavesApi.Get(number);
        Say(Outcome(new Line()).Text("第").Num(number).Text("/").Num((long)WavesApi.WAVES).Text("波【").Text(wave.name).Text("】自").Text(BattleApi.FrontName()).Text("来：").Text(wave.hint).Text("。军旗").Num(StateApi.banners));
        result = NOTHING;
    }

    /** The last battle, packed, for the interface. */
    public static long Last()
    {
        return lastPacked;
    }

    public static void Initialize()
    {
    }
}
