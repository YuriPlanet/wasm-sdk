using System;
using System.Collections.Generic;
using Vera20k;
using ProtoApi = Examples.MusterField.Shared.SharedProtoModule;
using BattleApi = Examples.MusterField.Simulation.BattleModule;
using CampaignApi = Examples.MusterField.Simulation.CampaignModule;
using PerksApi = Examples.MusterField.Simulation.PerksModule;
using ShopApi = Examples.MusterField.Simulation.ShopModule;
using StateApi = Examples.MusterField.Simulation.StateModule;
using static Examples.MusterField.Simulation.VarsModule;

using Examples.MusterField.Shared;

namespace Examples.MusterField.Simulation;

internal static class UiModule
{
    public static int VARS = 14;

    /** The variables in `values` order. */
    public static HouseVar[] ALL = [MfPhase, MfWave, MfBanners, MfRank, MfPicks, MfFlags, MfOffers, MfChoices, MfCompanyLow, MfCompanyHigh, MfTaken, MfBattle, MfFront, MfLast];

    /** What each variable was last written as, so an unchanged one costs no host call. */
    public static long[] WRITTEN = new long[VARS];

    public static long[] VALUES = new long[VARS];

    /** Writes the variables that changed. Every frame once the camp is open. */
    public static void Publish()
    {
        if (StateApi.phase == StateApi.WAITING) {
            return;
        }
        var player = StateApi.Player();
        ShopApi.UiView();
        BattleApi.Standing();
        long taken = 0;
        for (var perk = 0; perk < PerksApi.PERKS; perk++) {
            taken = ProtoApi.WithTaken(taken, perk, PerksApi.TakenOf(perk));
        }
        VALUES[0] = StateApi.phase;
        VALUES[1] = StateApi.wave;
        VALUES[2] = StateApi.banners;
        VALUES[3] = StateApi.campRank;
        VALUES[4] = StateApi.picks;
        VALUES[5] = ShopApi.viewFlags;
        VALUES[6] = ShopApi.viewOffers;
        VALUES[7] = ShopApi.viewChoices;
        VALUES[8] = ShopApi.viewCompanyLow;
        VALUES[9] = ShopApi.viewCompanyHigh;
        VALUES[10] = taken;
        VALUES[11] = ProtoApi.Battle(BattleApi.standingOurs, BattleApi.standingTheirs, BattleApi.standingArrived);
        VALUES[12] = BattleApi.FrontIndex();
        VALUES[13] = CampaignApi.Last();
        for (var at = 0; at < VARS; at++) {
            var value = VALUES[at];
            if (WRITTEN[at] != value && ALL[at].Set(player, value) == Vera20k.Status.Ok) {
                WRITTEN[at] = value;
            }
        }
    }

    /**
     * A button's message: `[what, index]` from the player, in a muster. The
     * order it stands for joins the frame's orders.
     */
    public static void Message(long sender, ReadOnlySpan<byte> data)
    {
        if (data.Length != 2) {
            return;
        }
        if (sender != StateApi.Player() || StateApi.phase != StateApi.MUSTER) {
            return;
        }
        ShopApi.UiOrder(data[0], (int)data[1]);
    }

    public static void Initialize()
    {
    }
}
