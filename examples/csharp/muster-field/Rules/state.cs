using System;
using System.Collections.Generic;
using Vera20k;
using static Examples.MusterField.Shared.SharedDataIndexModule;

using Examples.MusterField.Shared;

namespace Examples.MusterField.Simulation;

internal static class StateModule
{
    public static long WAITING = 0;

    public static long MUSTER = 1;

    public static long BATTLE = 2;

    public static long OVER = 3;

    public static long phase = WAITING;

    public static long playerHouse = Refs.None;

    public static long enemyHouse = Refs.None;

    public static long campCell = Refs.None;

    public static void SetPhase(long value)
    {
        phase = value;
    }

    public static long Player()
    {
        return playerHouse;
    }

    public static long Enemy()
    {
        return enemyHouse;
    }

    /** The middle cell of the offer row; everything is placed from it. */
    public static long Camp()
    {
        return campCell;
    }

    public static void SetSides(long player, long enemy, long camp)
    {
        playerHouse = player;
        enemyHouse = enemy;
        campCell = camp;
    }

    /** The wave the player faces next, from 1. `campaign` writes it. */
    public static long wave = 1;

    /** Banners left; none is the end. `campaign` writes it. */
    public static long banners = 0;

    /** The camp's rank, 0 to 2. `shop` writes it. */
    public static long campRank = 0;

    /** Supply picks the player has yet to make. `campaign` adds for waves, `shop` for merges and takes them away. */
    public static long picks = 0;

    public static void SetWave(long value)
    {
        wave = value;
    }

    public static void SetBanners(long value)
    {
        banners = value;
    }

    public static void SetCampRank(long value)
    {
        campRank = value;
    }

    public static void SetPicks(long value)
    {
        picks = value;
    }

    // One hired mercenary per place. It outlives its unit: the dead return
    // next muster.
    /** Index in `MERCS`; −1 for an empty place. */
    public static long[] memberKind = new long[MAX_COMPANY];

    /** 1 for a champion. */
    public static long[] memberChampion = new long[MAX_COMPANY];

    /** Its place in the line, a cell reference. */
    public static long[] memberHome = new long[MAX_COMPANY];

    /** Its unit on the field, or `NO_HANDLE`. */
    public static long[] memberUnit = new long[MAX_COMPANY];

    public static bool IsEmpty(int at)
    {
        return memberKind[at] < 0;
    }

    public static bool IsChampion(int at)
    {
        return memberChampion[at] == 1;
    }

    public static int KindOf(int at)
    {
        var kind = memberKind[at];
        return kind < 0 ? 0 : (int)kind;
    }

    /** Member `at`'s unit, or `NO_HANDLE`. */
    public static long UnitOf(int at)
    {
        return memberUnit[at];
    }

    public static void ClearMember(int at)
    {
        memberKind[at] = -1;
        memberChampion[at] = 0;
        memberHome[at] = Refs.None;
        memberUnit[at] = Refs.None;
    }

    /** The raiders on the field, or `NO_HANDLE`. `battle` writes it. */
    public static long[] raiders = new long[MAX_RAIDERS];

    public static void Initialize()
    {
        for (var at = 0; at < MAX_COMPANY; at++) {
            memberKind[at] = -1;
        }
    }
}
