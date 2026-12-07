using System;
using System.Collections.Generic;
using Vera20k;

namespace Examples.MusterField.Shared;

internal static class SharedCampModule
{
    // The camp's sizes and prices, by camp rank where they grow. (Owner: shop)
    /** Offers in the row. */
    public static int[] ROW = [3, 4, 5];

    /** Places in the company. */
    public static int[] PLACES = [5, 7, 9];

    /** Percent of the draws that are of tier 0, 1 and 2, three per rank. */
    public static int[] ODDS = [88, 12, 0, 52, 38, 10, 28, 44, 28];

    /** What raising the camp from rank 0 and from rank 1 costs. */
    public static int[] IMPROVE = [600, 1400];

    public static int REDRAW = 50;

    /**
     * A dismissal pays back this part of the price. With a champion paid back
     * as three, more would make merge and dismiss a cheap way to supplies.
     */
    public static int REFUND_PERCENT = 50;

    /** `rank` held to the ranks there are. */
    public static int Rank(long rank)
    {
        var held = rank < 0 ? 0 : rank;
        return (int)Math.Min(held, (long)(ROW.Length - 1));
    }

    /** What dismissing a member pays back. */
    public static int Refund(int price, bool champion)
    {
        var three = champion ? 3 : 1;
        return three * ((price * REFUND_PERCENT) / 100);
    }

    public static void Initialize()
    {
    }
}
